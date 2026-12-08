"""Place the two licensed GLB buildings and pack their base-color maps for Unity."""
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector


HOUSES = (
    ('Nhà Ngoại Môn phía bắc', 'Chinese Teahouse', 'vinish-chinese-teahouse.glb'),
    ('Nhà Nội Môn phía nam', 'Stilt House', 'vinish-stilt-house.glb'),
)
SOURCE = 'https://vinish.dev/free-3d-models/chinese-buildings'
LICENSE = 'https://creativecommons.org/licenses/by/4.0/'


def bounds(obj):
    points = [obj.matrix_basis @ Vector(vertex) for vertex in obj.bound_box]
    return tuple(min(p[i] for p in points) for i in range(3)), tuple(max(p[i] for p in points) for i in range(3))


def place_house(path, old, title):
    lo, hi = bounds(old)
    center = tuple((lo[i]+hi[i])/2 for i in (0,1))
    width = hi[0]-lo[0]
    depth = min(width*.82, hi[1]-lo[1]+1.2)
    height = max(hi[2]-lo[2], width*.62)
    original_objects = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    created = set(bpy.context.scene.objects)-original_objects
    meshes = [obj for obj in created if obj.type=='MESH']
    if len(meshes)!=1:
        raise ValueError(f'{path.name} should contain one building mesh')
    house = meshes[0]
    transform = house.matrix_world.copy()
    house.parent = None
    house.matrix_world = Matrix.Identity(4)
    house.data.transform(transform)
    house.data.update()
    low,high = bounds(house)
    house.scale = tuple(span/(high[i]-low[i]) for i,span in enumerate((width,depth,height)))
    house.location = (*(center[i]-(low[i]+high[i])*.5*house.scale[i] for i in (0,1)),
                      lo[2]-low[2]*house.scale.z)
    collection = old.users_collection[0]
    for previous in list(house.users_collection):
        previous.objects.unlink(house)
    collection.objects.link(house)
    name = old.name
    for extra in created-{house}:
        bpy.data.objects.remove(extra,do_unlink=True)
    bpy.data.objects.remove(old,do_unlink=True)
    house.name = name
    house['source'] = f'{title} — Vinish.dev'
    house['source_url'] = SOURCE
    house['license'] = 'CC BY 4.0'
    house['license_url'] = LICENSE
    house['changes'] = 'Scaled and positioned for the Thanh Huyen Tong courtyard.'
    return house


def texture_image(material):
    bsdf = next(node for node in material.node_tree.nodes if node.type=='BSDF_PRINCIPLED')
    color = bsdf.inputs['Base Color']
    node = color.links[0].from_node if color.is_linked else None
    return (node.image if node and node.type=='TEX_IMAGE' else None, tuple(color.default_value))


def make_atlas(houses, destination):
    cut, size, padding = 4, 256, 4
    inner = size-2*padding
    pixels = np.ones((cut*size,cut*size,4),dtype=np.float32)
    images = {}
    for house in houses:
        mesh = house.data
        mats = [texture_image(material) for material in mesh.materials]
        existing=mesh.uv_layers.get('FortressTile')
        if existing is not None:
            mesh.uv_layers.remove(existing)
        existing=mesh.color_attributes.get('SectColor')
        if existing is not None:
            mesh.color_attributes.remove(existing)
        if len(mesh.uv_layers)!=1:
            raise ValueError(f'{house.name} requires a single base UV layer')
        mesh.uv_layers.new(name='FortressTile')
        shading = mesh.color_attributes.new(name='SectColor',type='FLOAT_COLOR',domain='CORNER')
        uvs, colors = [], []
        for face in mesh.polygons:
            image,rgba = mats[face.material_index]
            cell = (0,0)
            if image is not None:
                if image not in images:
                    index=len(images)
                    if index>=cut*cut-1:
                        raise ValueError('The imported-house texture atlas is full')
                    x,y=index%cut,index//cut
                    images[image]=(x/cut,1+y/cut)
                    w,h=map(int,image.size)
                    source=np.empty(w*h*4,dtype=np.float32)
                    image.pixels.foreach_get(source)
                    colors_image=source.reshape(h,w,4)
                    xs=np.rint(np.linspace(0,w-1,inner)).astype(int)
                    ys=np.rint(np.linspace(0,h-1,inner)).astype(int)
                    region=np.pad(colors_image[np.ix_(ys,xs)],((padding,padding),(padding,padding),(0,0)),mode='edge')
                    pixels[y*size:(y+1)*size,x*size:(x+1)*size]=region
                cell=images[image]
                rgba=(1,1,1,1)
            uvs.extend(cell*len(face.loop_indices))
            colors.extend(rgba*len(face.loop_indices))
        mesh.uv_layers[1].uv.foreach_set('vector',uvs)
        shading.data.foreach_set('color',colors)
    atlas=bpy.data.images.new('Nhà cổ Vinish.dev • base colors',width=cut*size,height=cut*size)
    atlas.colorspace_settings.name='Non-Color'
    atlas.pixels.foreach_set(pixels.ravel())
    atlas.filepath_raw=str(destination)
    atlas.file_format='PNG'
    atlas.save()
    bpy.data.images.remove(atlas)


def encode_unity_house_tiles(house):
    # Keep the repeating base UVs. Encode the atlas tile in alpha for Unity's FBX shader.
    mesh = house.data
    cells = mesh.uv_layers['FortressTile'].uv
    shades = mesh.color_attributes['SectColor'].data
    for cell, shade in zip(cells, shades):
        x, y = cell.vector
        tile = round(x * 4) + round((y - 1) * 4) * 4 if y >= 1 else 15
        shade.color[3] = tile / 15


def install_houses(project, scene):
    references=Path(project)/'Tools/Blender/References'
    houses=[]
    for name,title,filename in HOUSES:
        old=scene.objects[name]
        if old.get('source_url')==SOURCE:
            houses.append(old)
        else:
            houses.append(place_house(references/filename,old,title))
    atlas_path=Path(project)/'Assets/Resources/Fortress/HouseMaterials.png'
    if not atlas_path.exists() or any(len(house.data.uv_layers)==1 for house in houses):
        make_atlas(houses,atlas_path)
    return houses
