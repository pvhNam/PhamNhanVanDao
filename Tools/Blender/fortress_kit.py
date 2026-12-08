"""Fit the model generators from Khánh's Blender kit to positions in the fortress."""
import math
import subprocess
from pathlib import Path

import bpy
from mathutils import Vector

import sect_assets
import sect_kit


class KhánhKit:
    def __init__(self, scene, project, palette):
        self.scene = scene
        self.project = project
        self.palette = palette
        self.templates = {}
        sect_kit.scene = scene
        sect_kit.S.mats = {}
        sect_kit.S.reg = []

    def build_tower(self):
        temporary = self.project / 'Logs'
        temporary.mkdir(exist_ok=True)
        subprocess.run([bpy.app.binary_path, '-b', '--python-exit-code', '1',
                        '-P', str(Path(__file__).with_name('cuu_tang_thap.py')), '--',
                        str(temporary), 'preview', '--geometry-only', '--hexagonal'], check=True)
        with bpy.data.libraries.load(str(temporary / 'CuuTangThapGeometry.blend')) as (source, target):
            target.objects = source.objects
        objects = [obj for obj in target.objects if obj.type in ('MESH', 'CURVE')]
        for obj in objects:
            self.scene.collection.objects.link(obj)
        return objects

    def template(self, name, roof):
        key = (name, roof)
        if key in self.templates:
            return self.templates[key]
        print(f'Fortress: reusing {name} ({roof or "original materials"})', flush=True)
        if name == 'CuuTangThap':
            original = self.build_tower()
        else:
            sect_kit.S.objs = []
            sect_kit.S.footprint = []
            sect_kit.S.lights = []
            sect_assets.ASSETS[name][0]()
            original = sect_kit.S.objs
        keep = original
        if name == 'MainHall':
            # The fortress has an extended podium and the required broad 14-step flight.
            keep = [obj for obj in original if not obj.name.startswith(
                ('main terrace', 'main floor', 'main stairs', 'main balustrade'))]
        result = self.join_model(name, keep, roof)
        for obj in original:
            bpy.data.objects.remove(obj, do_unlink=True)
        self.templates[key] = result
        return result

    def join_model(self, name, objects, roof):
        verts, faces, uvs, surface, smoothing = [], [], [], [], []
        foliage = []
        variants = {}
        for obj in objects:
            source = obj.data
            for material in source.materials:
                if material not in variants:
                    variants[material] = self.match_surface(material, roof)
            if obj.type == 'CURVE':
                for spline in source.splines:
                    points = [obj.matrix_world @ Vector(point.co[:3]) for point in spline.points]
                    radii = [source.bevel_depth * point.radius for point in spline.points]
                    rings, tube_faces = self.curve_mesh(points, radii, spline.use_cyclic_u)
                    offset = len(verts)
                    verts.extend(rings)
                    faces.extend(tuple(offset + index for index in face) for face in tube_faces)
                    uvs.extend([(0, 0)] * sum(map(len, tube_faces)))
                    surface.extend([variants[source.materials[0]]] * len(tube_faces))
                    smoothing.extend([True] * len(tube_faces))
                    foliage.extend([.5] * len(rings))
                continue
            offset = len(verts)
            verts.extend(tuple(obj.matrix_world @ v.co) for v in source.vertices)
            layer = source.uv_layers.active
            leaf = source.attributes.get('leafvar')
            foliage.extend((item.value for item in leaf.data) if leaf else [.5] * len(source.vertices))
            for polygon in source.polygons:
                faces.append(tuple(offset + index for index in polygon.vertices))
                uvs.extend(tuple(layer.data[index].uv) if layer else (0, 0) for index in polygon.loop_indices)
                material = source.materials[polygon.material_index]
                surface.append(variants[material])
                smoothing.append(polygon.use_smooth)
        mesh = bpy.data.meshes.new(name + ' • Khánh')
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        uv = mesh.uv_layers.new(name='UVMap')
        uv.uv.foreach_set('vector', [value for pair in uvs for value in pair])
        colors = mesh.color_attributes.new(name='SectColor', type='FLOAT_COLOR', domain='CORNER')
        leafvar = mesh.attributes.new('leafvar','FLOAT','POINT')
        leafvar.data.foreach_set('value', foliage)
        slots, vertex_colors = {}, []
        for polygon, (material, tint), smooth in zip(mesh.polygons, surface, smoothing):
            if material not in slots:
                slots[material] = len(mesh.materials)
                mesh.materials.append(material)
            polygon.material_index = slots[material]
            polygon.use_smooth = smooth
            if any(kind in material.name.lower() for kind in ('needle','leaf','leaves')):
                for index in polygon.vertices:
                    factor=.86+foliage[index]*.39
                    vertex_colors.extend((*[min(1, c*factor) for c in tint[:3]], tint[3]))
            else:
                vertex_colors.extend(tint * len(polygon.loop_indices))
        colors.data.foreach_set('color', vertex_colors)
        low = tuple(min(v[i] for v in verts) for i in range(3))
        high = tuple(max(v[i] for v in verts) for i in range(3))
        return mesh, low, high

    @staticmethod
    def curve_mesh(points, radii, closed):
        count, sides = len(points), 8
        if count < 2 or not any(radii):
            return [], []
        vertices = []
        for i, point in enumerate(points):
            a = points[(i-1) % count] if closed else points[max(i-1,0)]
            b = points[(i+1) % count] if closed else points[min(i+1,count-1)]
            axis = (b-a).normalized()
            u = axis.orthogonal().normalized()
            v = axis.cross(u)
            for k in range(sides):
                angle = k*math.tau/sides
                vertices.append(tuple(point + (math.cos(angle)*u + math.sin(angle)*v)*radii[i]))
        faces = []
        for i in range(count if closed else count-1):
            following = (i+1) % count
            for k in range(sides):
                after = (k+1) % sides
                faces.append((i*sides+k, i*sides+after, following*sides+after, following*sides+k))
        return vertices, faces

    def match_surface(self, material, roof):
        label = material.name.lower()
        shader = next((n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        tint = tuple(shader.inputs['Base Color'].default_value) if shader else tuple(material.diffuse_color)
        if 'rooftile' in label and roof:
            tint = self.palette[roof]
            material = sect_kit.roof_tiles(tuple(v*.64 for v in tint[:3]),
                                          tuple(v*1.54 for v in tint[:3]), name='Ngói ' + roof)
        elif 'ridge' in label and roof == 'jade':
            material, tint = sect_kit.GOLD(), self.palette['gold']
        elif 'window' in label or 'lantern' in label:
            tint = self.palette['lantern']
        elif 'needle' in label:
            tint = self.palette['leaf'] if 'inner' not in label else self.palette['leaf_dark']
        return material, tint

    def place(self, name, asset, collection, x, y, *, dims, roof=None, base=0, angle=0):
        mesh, low, high = self.template(asset, roof)
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj['source'] = f'Khánh • {asset}'
        obj.scale = tuple(dims[i] / (high[i] - low[i]) for i in range(3))
        obj.location = (x - (high[0]+low[0])*.5*obj.scale.x,
                        y - (high[1]+low[1])*.5*obj.scale.y, base - low[2]*obj.scale.z)
        obj.rotation_euler.z = angle
        return obj
