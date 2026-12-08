"""Build the three-ring fortress as editable Blender meshes and export a Unity FBX.

blender -b --python fortress.py -- <project-directory>
The saved 2D walls and building footprints supply the plan, in Unity units.
"""
import math
import random
import re
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from fortress_kit import KhánhKit
from fortress_imports import encode_unity_house_tiles, install_houses
from fortress_surfaces import ROUTES, atlas, material_nodes, near_route

ELEVATION = math.radians(65)
SIN, COS = math.sin(ELEVATION), math.cos(ELEVATION)
WIDTH, HEIGHT, PPU = 1448, 1086, 8
randomizer = random.Random(327)


def pixel(x, y, z=0):
    """Match a point in the approved plan after the 65° orthographic projection."""
    return ((x - WIDTH / 2) / PPU, ((HEIGHT / 2 - y) / PPU - z * COS) / SIN)


def linear(hexcode):
    channels = [int(hexcode[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in channels) + (1,)


COLORS = {name: linear(rgb) for name, rgb in {
    'stone': 'a8aaa0', 'rim': 'cdccbb', 'joint': '8b9187', 'plaza': 'd5c8b2',
    'road': 'bbae95', 'granite': 'b8b1a0', 'gold': 'de9d3f', 'lantern': 'ffc257',
    'red': '913e28', 'wood': '67452e', 'dark': '402a25', 'linen': 'ecdfbd',
    'blue': '344d63', 'blue_light': '56748c', 'jade': '246b54', 'jade_light': '448e70',
    'ochre': '9f692c', 'ochre_light': 'cf9950', 'grass': '788951', 'lush': '536d45',
    'leaf_dark': '3e6241', 'leaf': '537c49', 'leaf_light': '759354',
    'plum_dark': '964d61', 'pink': 'b6737f', 'pink_light': 'd8989b',
    'water': '367979', 'water_edge': '4e8a72', 'soil': '826140', 'field': 'a9a454',
    'carved': 'bea98d', 'seal': 'c7b692', 'courtyard': 'c7b99e', 'curb': 'bcb6a4',
    'step': 'bfbfb0', 'brush': '83915a', 'bark': '675343',
}.items()}
SURFACES = {'road':1,'plaza':5,'granite':1,'stone':2,'carved':3,'seal':4,'courtyard':5,
            'step':6,'grass':7}


class Geometry:
    """A single editable mesh part, with face colors stored on its corners."""

    def __init__(self):
        self.vertices = []
        self.faces = []
        self.colors = []
        self.tiles = []
        self.smooth = []

    def add(self, vertices, faces, color, smooth=False):
        start = len(self.vertices)
        self.vertices.extend(vertices)
        self.faces.extend(tuple(start + index for index in face) for face in faces)
        self.colors.extend([COLORS[color]] * len(faces))
        self.tiles.extend([SURFACES.get(color,0)] * len(faces))
        self.smooth.extend([smooth] * len(faces))

    def box(self, x, y, z, w, d, h, color, angle=0):
        c, s = math.cos(angle), math.sin(angle)
        corners = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
        self.add([(x + a*c - b*s, y + a*s + b*c, top) for top in (z, z + h) for a, b in corners],
                 [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                  (2, 3, 7, 6), (3, 0, 4, 7)], color)

    def prism(self, x, y, z, bottom, top, h, color, sides=12, sy=1.0):
        corners = [(math.cos(math.tau*(i+.5)/sides), sy*math.sin(math.tau*(i+.5)/sides))
                   for i in range(sides)]
        self.add([(x + a*r, y + b*r, zz) for r, zz in ((bottom, z), (top, z+h)) for a, b in corners],
                 [tuple(reversed(range(sides))), tuple(range(sides, sides*2))]
                 + [(i, (i+1) % sides, (i+1) % sides+sides, i+sides) for i in range(sides)], color)

    def beam(self, a, b, width, height, color, z=0):
        dx, dy = b[0]-a[0], b[1]-a[1]
        self.box((a[0]+b[0])/2, (a[1]+b[1])/2, z, math.hypot(dx, dy)+.05,
                 width, height, color, math.atan2(dy, dx))

    def trim(self, a, b, width, color):
        dx,dy=b[0]-a[0],b[1]-a[1]
        length=max(.001,math.hypot(dx,dy))
        nx,ny=-dy/length*width/2,dx/length*width/2
        ax,ay,az=a
        bx,by,bz=b
        self.add([(ax-nx,ay-ny,az),(bx-nx,by-ny,bz),(bx+nx,by+ny,bz),(ax+nx,ay+ny,az),
                  (ax-nx,ay-ny,az+width*.6),(bx-nx,by-ny,bz+width*.6),
                  (bx+nx,by+ny,bz+width*.6),(ax+nx,ay+ny,az+width*.6)],
                 [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],color)

    def branch(self, a, b, base, tip, color):
        point, end = Vector(a), Vector(b)
        axis = (end-point).normalized()
        u = axis.orthogonal().normalized()
        v = axis.cross(u)
        ring = [u*math.cos(k*math.tau/7)+v*math.sin(k*math.tau/7) for k in range(7)]
        self.add([tuple(center+direction*radius) for center,radius in ((point,base),(end,tip)) for direction in ring],
                 [(i,(i+1)%7,(i+1)%7+7,i+7) for i in range(7)], color, True)

    def canopy(self, center, radii, color, rng):
        x,y,z=center
        rx,ry,rz=radii
        sides,rows=10,5
        vertices=[(x,y,z-rz),(x,y,z+rz)]
        for level in range(1,rows):
            t=math.pi*level/rows
            for k in range(sides):
                phase=math.tau*k/sides
                r=math.sin(t)*rng.uniform(.8,1.19)
                vertices.append((x+rx*r*math.cos(phase),y+ry*r*math.sin(phase),
                                 z-rz*math.cos(t)*rng.uniform(.92,1.08)))
        faces=[]
        for k in range(sides):
            b=(k+1)%sides
            faces.append((0,2+b,2+k))
            for r in range(rows-2):
                base=2+r*sides
                faces.append((base+k,base+b,base+b+sides,base+k+sides))
            last=2+(rows-2)*sides
            faces.append((last+k,last+b,1))
        self.add(vertices,faces,color,True)

    def link(self, name, collection, material):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        colors = mesh.color_attributes.new(name='SectColor', type='FLOAT_COLOR', domain='CORNER')
        values = [channel for face, rgba in zip(mesh.polygons, self.colors)
                  for _ in face.loop_indices for channel in rgba]
        colors.data.foreach_set('color', values)
        uv = mesh.uv_layers.new(name='FortressUV')
        tile = mesh.uv_layers.new(name='FortressTile')
        coords, indices = [], []
        for face, index, smooth in zip(mesh.polygons, self.tiles, self.smooth):
            points = [self.vertices[vertex] for vertex in face.vertices]
            coords.extend(surface_uv(points, face.normal, index))
            indices.extend((index % 4 / 4, index // 4 / 2) * len(points))
            face.use_smooth = smooth
        uv.uv.foreach_set('vector',coords)
        tile.uv.foreach_set('vector',indices)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        return obj


def surface_uv(points, normal, index):
    if index == 7:
        return [value for x,y,_ in points for value in (x/35 + y*.004,y/32)]
    if index == 4 and abs(normal.z) > .7:
        left,bottom,_ = (min(p[k] for p in points) for k in range(3))
        w,h = (max(p[k] for p in points)-min(p[k] for p in points) for k in (0,1))
        return [value for x,y,_ in points for value in ((x-left)/w,(y-bottom)/h)]
    if abs(normal.z) > .65 or index in (1,5):
        return [value for x,y,_ in points for value in (x/6.7,y/5.7)]
    axis = 0 if abs(normal.y) > abs(normal.x) else 1
    low = min(p[2] for p in points)
    span = max(.01,max(p[2] for p in points)-low)
    return [value for p in points for value in
            (p[axis]/(1.35 if index==3 else 5.2), (p[2]-low)/span*.94+.03 if index==3 else p[2]/3.9)]


def pave_route(geometry, route, width, color, height):
    points = [Vector(pixel(*point)) for point in route]
    closed = points[0] == points[-1]
    if closed:
        points.pop()
    rows = []
    for i,p in enumerate(points):
        before = points[i-1] if i or closed else p
        after = points[(i+1)%len(points)] if i+1<len(points) or closed else p
        axes = [(b-a).normalized() for a,b in ((before,p),(p,after)) if a != b]
        normals = [Vector((-direction.y,direction.x)) for direction in axes]
        side = sum(normals,Vector((0,0))).normalized()
        miter = min(1.65,1/max(.1,side.dot(normals[0])))
        unit = side * miter / (2*PPU)
        rows.append([p+unit*w for w in (-width-2,-width,width,width+2)])
    if closed:
        rows.append(rows[0])
    for a,b in zip(rows,rows[1:]):
        for j in range(3):
            h = height if j==1 else height+.006
            geometry.add([(p.x,p.y,h) for p in (a[j],b[j],b[j+1],a[j+1])],
                         [(0,1,2,3)], color if j==1 else 'curb')


def blocks(scene_file):
    text = scene_file.read_text(encoding='utf-8-sig')
    names, positions, edges, boxes = {}, {}, [], []
    pair = r'\{x: ([-\d.eE+]+), y: ([-\d.eE+]+)\}'
    for kind, oid, data in re.findall(r'(?ms)^--- !u!(\d+) &(\d+)\r?\n(.*?)(?=^---|\Z)', text):
        if kind == '1':
            label = re.search(r'^  m_Name: ("[^"]*"|[^\n]*)', data, re.M)[1].strip()
            if label.startswith('"'):
                label = re.sub(r'\\(?:u([0-9a-fA-F]{4})|x([0-9a-fA-F]{2}))',
                               lambda m: chr(int(m[1] or m[2], 16)), ' '.join(line.strip() for line in label[1:-1].splitlines()))
            names[oid] = label
        elif kind in ('4', '61', '68'):
            owner = re.search(r'^  m_GameObject: \{fileID: (\d+)\}', data, re.M)[1]
            if kind == '4':
                xyz = re.search(r'^  m_LocalPosition: \{x: ([-\d.eE+]+), y: ([-\d.eE+]+), z:', data, re.M)
                positions[owner] = (float(xyz[1]), float(xyz[2])/SIN)
            elif kind == '61':
                size = re.search(r'^  m_Size: ' + pair, data, re.M)
                boxes.append((owner, float(size[1]), float(size[2])/SIN))
            else:
                radius = float(re.search(r'^  m_EdgeRadius: ([-\d.eE+]+)', data, re.M)[1])
                points = [(float(x), float(y)/SIN) for x,y in re.findall(r'^  - ' + pair, data, re.M)]
                edges.append((owner, radius, points))
    if len(edges) < 20 or len(boxes) < 25:
        raise ValueError('The Unity fortress plan is missing its wall and building collision layout.')
    return [(names[k], r, p) for k,r,p in edges], [
        (names[k], *positions[k], w, d) for k,w,d in boxes if names[k] != 'Player'
    ]


def tile_roof(g, x, y, base, w, d, rise, color):
    # Hipped eaves flare upwards at the four corners. Alternating rows suggest tile courses.
    rings = 7
    contour = []
    for row in range(rings + 1):
        t = row / rings
        hx = w / 2 * (1 - .43*t)
        hy = max(.06, d / 2 * (1 - t))
        points = []
        for side in range(4):
            for k in range(8):
                u = k/8
                a, b = ((-hx,-hy),(hx,-hy),(hx,hy),(-hx,hy))[side]
                c, e = ((hx,-hy),(hx,hy),(-hx,hy),(-hx,-hy))[side]
                corner = (abs(u-.5)*2)**5 * (1-t)**2 * rise*.42
                points.append((x+a+(c-a)*u, y+b+(e-b)*u, base+rise*t**1.65+corner))
        contour.append(points)
    for row in range(rings):
        lower, upper = contour[row:row+2]
        for i in range(32):
            j = (i+1) % 32
            tint = color+'_light' if i % 4 == 1 else color
            g.add([lower[i], lower[j], upper[j], upper[i]], [(0,1,2,3)], tint)
    g.add(contour[-1], [tuple(range(32))], color)
    trim='gold' if color == 'jade' else color+'_light'
    for i in range(32):
        g.trim(contour[0][i],contour[0][(i+1)%32],.10,trim)
    for corner in (0,8,16,24):
        for a,b in zip(contour,contour[1:]):
            g.trim(a[corner],b[corner],.11,trim)
        ax,ay,az=contour[0][corner]
        sx,sy=math.copysign(1,ax-x),math.copysign(1,ay-y)
        g.trim((ax,ay,az),(ax+.23*sx,ay+.16*sy,az+rise*.23),.11,trim)
    g.box(x,y,base+rise,w*.59,.16,.17,trim)
    for sign in (-1,1):
        g.prism(x+sign*w*.294,y,base+rise,.11,.035,.32,'gold',8)


def stairs(g, center, width, top_pixel, bottom_pixel, rise, count):
    """Build solid treads with their leading edges aligned to the Unity walk plane."""
    for index in range(count):
        height = rise*(index+1)/count
        south = bottom_pixel+(top_pixel-bottom_pixel)*index/count
        north = bottom_pixel+(top_pixel-bottom_pixel)*(index+1)/count
        x, y0 = pixel(center,south,height)
        _, y1 = pixel(center,north,height)
        g.box(x,(y0+y1)/2,0,width,y1-y0+.17,height,'step')


def wall_geometry(g, thickness, points, high):
    for a,b in zip(points,points[1:]):
        length = math.dist(a,b)
        thickness = max(.32, thickness)
        g.beam(a,b,thickness,high,'stone')
        g.beam(a,b,thickness+.14,.15,'rim',high)
        g.beam(a,b,thickness+.14,.17,'joint',.19)
        if high > 2:
            g.beam(a,b,thickness+.18,.32,'carved',high-.52)
        joints = math.floor(length/2.5)
        for i in range(1,joints+1):
            t=i/(joints+1)
            x,y=(a[k]+(b[k]-a[k])*t for k in range(2))
            angle=math.atan2(b[1]-a[1],b[0]-a[0])
            g.box(x,y,high-.13,.10,thickness+.17,.27,'joint',angle)
    if high < 2:
        for x,y in points[1:-1]:
            g.box(x,y,0,thickness+.18,thickness+.18,high+.19,'stone')
            g.box(x,y,high+.19,thickness+.28,thickness+.28,.13,'curb')


def garden_tree(g, x, y, size, blossom=False):
    phase=randomizer.uniform(0,math.tau)
    junction=(x+.16*size,y-.09*size,1.28*size)
    crown=(x+.23*size,y-.12*size,2.78*size)
    g.branch((x,y,0),junction,.17*size,.104*size,'bark')
    g.branch(junction,crown,.104*size,.027*size,'bark')
    tones=('plum_dark','pink','pink_light') if blossom else ('leaf_dark','leaf','leaf_light')
    for i in range(6):
        theta=phase+i*math.tau/6
        dx,dy=math.cos(theta)*size,math.sin(theta)*size
        cz=size*randomizer.uniform(1.68,2.53)
        fork=(x+dx*.57,y+dy*.57,cz-.36*size)
        tip=(x+dx,y+dy,cz)
        g.branch(junction,fork,.066*size,.043*size,'bark')
        g.branch(fork,tip,.043*size,.015*size,'bark')
        g.canopy(tip,(size*.65,size*.56,size*.47),tones[i%2],randomizer)
        g.canopy((tip[0]*.69+x*.31,tip[1]*.69+y*.31,cz+size*.37),
                 (size*.47,size*.51,size*.37),tones[1+i%2],randomizer)
    g.canopy(crown,(size*.76,size*.63,size*.57),tones[2],randomizer)


def grass_tuft(g,x,y,size):
    for blade in range(5):
        a=randomizer.uniform(0,math.tau)
        lean=size*randomizer.uniform(.14,.38)
        dx,dy=math.sin(a)*lean,math.cos(a)*lean
        h=size*randomizer.uniform(.2,.65)
        start=(x+dx*.23,y+dy*.23,.02)
        g.add([start,(start[0]+dy*.18,start[1]-dx*.18,.03),
               (x+dx*.65,y+dy*.65,h*.65),(x+dx,y+dy,h)],[(0,1,2),(0,2,3)],
              ('lush','brush','leaf_light')[blade%3])


def covered_walk(g, x, y, length, roof, style):
    width,height=(1.35,2.62) if style=='outer' else (1.7,3.12)
    g.box(x,y,.055,width+.28,length,.155,'step')
    for side in (-1,1):
        for i in range(5):
            p=y+(i-2)*length*.22
            cx=x+side*width*.42
            g.prism(cx,p,.2,.22,.18,.21,'stone',8)
            g.prism(cx,p,.41,.126,.104,height-.41,'wood' if style=='outer' else 'red',8)
            g.box(cx,p,height-.31,.32,.37,.17,'gold' if style=='inner' else 'wood')
    g.box(x,y,height-.16,width+.25,length+.13,.25,'red')
    tile_roof(g,x,y,height+.09,width+.93,length+.56,.89,roof)


def configure(project):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    mat=bpy.data.materials.new('Fortress materials • vertex palettes')
    mat.use_nodes=True
    tex = atlas(project/'Assets/Resources/Fortress/AncientStone.png',
                project/'Tools/Blender/References/LeafyGrass_CC0.jpg')
    material_nodes(mat,tex)

    def collection(name):
        result=bpy.data.collections.new(name)
        scene.collection.children.link(result)
        return result

    land=collection('01 • Đường đi và địa hình')
    fort=collection('02 • Tường thành và cổng')
    outer=collection('03 • Ngoại Môn và Tạp Dịch')
    inner=collection('04 • Nội Môn và Thánh Điện')
    greenery=collection('05 • Cảnh quan')
    outer_homes=collection('07 • Cư xá Ngoại Môn — tây bắc')
    inner_homes=collection('08 • Viện đệ tử Nội Môn — đông nam')
    kit=KhánhKit(scene,project,COLORS)

    g=Geometry()
    g.box(0,0,-.34,WIDTH/PPU,HEIGHT/(PPU*SIN),.34,'grass')
    def pave(left,top,right,bottom, color, z=.028):
        x,y=pixel((left+right)/2,(top+bottom)/2)
        g.box(x,y,z,(right-left)/PPU,(bottom-top)/(PPU*SIN),.04,color)
    for ordinal,(_,width,color,points) in enumerate(ROUTES):
        pave_route(g,points,width,color,.063+ordinal*.0013)
    for area in [(229,300,377,626),(1071,300,1224,624),(228,691,468,822),(522,733,650,825),
                 (804,735,932,825),(990,716,1219,824),(419,362,520,538),(422,558,522,665),
                 (922,449,1039,673),(550,410,897,691)]:
        pave(*area,'plaza',.105)
    pave(694,686,754,709,'plaza',.101)
    for lx in (559,882):
        pave(lx,417,lx+5,683,'carved',.154)
    for py in (417,678):
        pave(564,py,882,py+5,'curb',.154)
    pave(425,622,517,656,'granite',.18)
    for (sx,sy),radius in [((724,520),8.9),((1200,224),1.8),((260,849),1.85),((1190,849),1.85)]:
        cx,cy=pixel(sx,sy)
        g.prism(cx,cy,.15,radius+.16,radius+.16,.023,'curb',64)
        g.prism(cx,cy,.173,radius,radius,.021,'seal',64)
    g.link('Pavement • đường đá, sân và phù điêu sen',land,mat)

    edges,buildings=blocks(project/'Assets/Scenes/ThanhHuyenTong.unity')
    for name,radius,points in edges:
        if name.startswith('Giới hạn') or len(points)<2 or name.startswith('Mép') or name.startswith('Lan can trái') or name.startswith('Lan can phải'):
            continue
        g=Geometry()
        defense=name.startswith('Tường vòng')
        wall_geometry(g,radius*2,points,2.55 if defense else .94)
        if defense:
            for x,y in points[1:-1]:
                g.box(x,y,0,1.62,1.62,2.98,'stone')
                tile_roof(g,x,y,2.98,2.44,2.44,.91,'blue')
        g.link(name,fort if defense else outer,mat)

    for label,gy,top,bottom,width in [('Tạp Dịch',987,985,1033,7.2),('Ngoại Môn',869,854,912,7.9),
                                     ('Nội Môn',744,745,788,7.1)]:
        g=Geometry()
        stairs(g,724,width,top,bottom,.95,7)
        height_y=pixel(724,top,.95)[1]
        gate_y=pixel(724,gy)[1]
        g.box(0,(height_y+gate_y)/2,.87,width,abs(height_y-gate_y)+1.15,.08,'rim')
        g.link('Nền và bậc thang cổng '+label,fort,mat)
        kit.place('Cổng '+label,'SectGate',fort,0,gate_y,dims=(width+3.35,4.2,5.95),
                  base=.95,roof='jade' if label=='Nội Môn' else 'blue')
    for gy in (62,182,260):
        kit.place(f'Cổng bắc {gy}','SectGate',fort,*pixel(724,gy),dims=(10.25,4.0,5.9),roof='blue')

    for name,x,y,w,d in buildings:
        if name.startswith(('Mặt tiền','Mé','Tháp','Hồ','Bệ khí')):
            continue
        color='jade' if 'Nội Môn' in name or 'Chân Truyền' in name else 'ochre' if 'Tạp Dịch' in name else 'blue'
        asset=('MartialHall' if 'Võ đường' in name else 'Library' if 'Giảng đường phía bắc' in name
               else 'DiscipleHouse')
        target=inner if ('Nội Môn' in name or 'Nhà Chân' in name or
                         name.startswith('Nhà Trưởng Lão ') and 'Ngoại' not in name) else outer
        h=min(6.0,max(3.35,w*.48))
        if name.startswith('Nhà Ngoại Môn'):
            target=outer_homes
            if name.endswith('phía bắc'):
                asset,h='Library',5.8
            if name.endswith('phía nam'):
                name,asset,h='Nhà sinh hoạt chung Ngoại Môn','MartialHall',4.2
        if name.startswith('Nhà Nội Môn'):
            target=inner_homes
            if name.endswith(('phía bắc','phía nam')):
                asset,h='ArtifactPavilion',7.2
        kit.place(name,asset,target,x,y,dims=(w+1.05,d+1.0,h),roof=color)

    for label, target, roofs, gate_pos, walks, style in [
            ('Ngoại Môn',outer_homes,'blue',(307,630),((244,489,8.8),(369,485,8.8)),'outer'),
            ('Nội Môn',inner_homes,'jade',(987,680),((934,576,6.6),(1031,579,6.9)),'inner')]:
        kit.place('Cổng viện ở '+label,'SectGate',target,*pixel(*gate_pos),dims=(6.5,2.35,4.65),roof=roofs)
        gallery=Geometry()
        for gx,gy,length in walks:
            covered_walk(gallery,*pixel(gx,gy),length,roofs,style)
        gallery.link('Hành lang có mái '+label,target,mat)

    g=Geometry()
    x,front=pixel(724,355,4.0)
    g.box(x,front+4.6,0,47.5,10.0,3.8,'stone')
    g.box(x,front+4.6,3.8,47.9,10.25,.22,'rim')
    stairs(g,724,23.0,355,411,4.0,14)
    for sign in (-1,1):
        _, stair_start=pixel(724,411)
        _, stair_top=pixel(724,355,4.0)
        g.trim((sign*11.7,stair_start,.57),(sign*11.7,stair_top,4.62),.47,'rim')
        for i in range(6):
            ratio=i/5
            yy=stair_start+(stair_top-stair_start)*ratio
            g.box(sign*11.7,yy,4*ratio,.53,.42,.78,'stone')
        for i in range(6):
            xx=sign*(12.35+2.01*i)
            g.box(xx,front-.34,4.01,.49,.48,.76,'stone')
        g.beam((sign*12.3,front-.34),(sign*23.0,front-.34),.37,.19,'rim',4.57)
        g.beam((sign*12.5,front-.478),(sign*23.2,front-.478),.11,.50,'carved',2.46)
    g.link('Hiên Thánh Điện và 14 bậc đá',inner,mat)
    kit.place('Thánh Điện • Chính điện của Khánh','MainHall',inner,x,front+5.75,
              dims=(46.9,9.4,10.45),base=4.02,roof='jade')
    for lx in (607,841):
        kit.place(f'Thạch sư Thánh Điện {lx}','GuardianLion',inner,*pixel(lx,415),dims=(1.95,2.35,2.65))

    g=Geometry()
    x,y=pixel(975,396)
    g.prism(x,y,.025,6.2,6.2,.04,'water_edge',24,sy=.73)
    g.prism(x,y,.075,5.78,5.78,.035,'water',28,sy=.72)
    g.link('Hồ sen cạnh Tháp Cửu Tầng',inner,mat)
    kit.place('Tháp Cửu Tầng lục giác','CuuTangThap',inner,x,y+.62,
              dims=(6.65,6.8,13.2),roof='blue')
    kit.place('Vạn Khí Các','ArtifactPavilion',outer,*pixel(879,773),dims=(12.8,8.5,8.0),roof='jade')
    kit.place('Lò đan ngoài hiên','AlchemyCauldron',outer,*pixel(626,805),dims=(2.5,2.3,3.25))
    for px,py in ((455,376),(917,412),(1027,436),(1057,770),(225,478),(1276,566)):
        kit.place(f'Tùng cảnh {px} {py}','Pine',greenery,*pixel(px,py),dims=(4.6,4.0,5.5))

    g=Geometry()
    for px,py,radius in [(1192,790,3.2),(942,631,2.1)]:
        x,y=pixel(px,py)
        g.prism(x,y,.16,radius+.32,radius+.32,.055,'rim',20,sy=.68)
        g.prism(x,y,.215,radius,radius,.03,'water',20,sy=.68)
        for _ in range(8):
            dx,dy = randomizer.uniform(-.63,.63)*radius, randomizer.uniform(-.45,.45)*radius
            g.prism(x+dx,y+dy,.25,.18,.17,.025,'leaf_light',7)
    g.link('Hồ sân Trưởng Lão và vườn Nội Môn',greenery,mat)

    g=Geometry()
    for sx in (545,904):
        for sy in range(427,683,32):
            x,y=pixel(sx,sy)
            g.prism(x,y,0,.17,.14,1.74,'dark',8)
            g.prism(x,y,1.65,.245,.245,.34,'lantern',8)
    for qx in (267,291,324,396,426):
        for qy in (752,778):
            x,y=pixel(qx,qy)
            g.prism(x,y,0,.14,.14,1.55,'wood',7)
            g.box(x,y,1.0,.81,.13,.13,'red')
    g.link('Đèn đá và cọc luyện võ',outer,mat)

    g=Geometry()
    for bounds in [(74,70,168,952),(1279,73,1371,956),(170,79,1281,149),(170,913,1274,972),
                   (221,206,1231,242),(413,315,531,656),(917,307,1038,655)]:
        l,t,r,b=bounds
        for sy in range(t,b,26):
            for sx in range(l,r,27):
                a=sx+randomizer.randint(-7,7)
                e=sy+randomizer.randint(-6,6)
                x,y=pixel(a,e)
                if near_route(a,e,16) or any(abs(x-bx)<w/2+.85 and abs(y-by)<d/2+1.0 for _,bx,by,w,d in buildings):
                    continue
                if randomizer.random()<.64:
                    garden_tree(g,x,y,randomizer.uniform(.65,1.35),randomizer.random()<.15)
    for px,py,size,flowers in [(487,320,1.48,True),(961,310,1.35,False),(1014,616,1.06,True),
                               (265,495,.93,True),(354,513,.87,False),(1055,899,1.22,False)]:
        garden_tree(g,*pixel(px,py),size,flowers)
    for corners in [(101,205),(93,443),(112,633),(1341,765),(563,930),(882,930)]:
        x,y=pixel(*corners)
        g.box(x,y,0,5,3.8,.1,'soil')
        for i in range(7):
            g.box(x+(i-3)*.62,y,.11,.25,3.4,.14,'field')
    g.link('Vườn tạp dịch, tre và cây hoa',greenery,mat)
    groundcover=Geometry()
    for zone in [(42,95,170,970),(1273,90,1397,959),(182,916,1283,956),(150,87,1310,158),
                 (428,303,532,653),(915,418,1048,674)]:
        a,b,c,d=zone
        for _ in range(110):
            px,py = randomizer.uniform(a,c), randomizer.uniform(b,d)
            x,y=pixel(px,py)
            if near_route(px,py,7) or any(abs(x-bx)<w/2+.32 and abs(y-by)<h/2+.32 for _,bx,by,w,h in buildings):
                continue
            for _ in range(4):
                grass_tuft(groundcover,x+randomizer.uniform(-.35,.35),y+randomizer.uniform(-.35,.35),
                           randomizer.uniform(.2,.53))
    groundcover.link('Thảm cỏ, lá non và cỏ mọc ven đường',greenery,mat)

    camera=bpy.data.cameras.new('Bản đồ 65°')
    view=bpy.data.objects.new('Bản đồ 65°',camera)
    scene.collection.objects.link(view)
    view.location=(0,-220*COS,220*SIN)
    view.rotation_euler=(-view.location).to_track_quat('-Z','Y').to_euler()
    camera.type='ORTHO'
    camera.ortho_scale=WIDTH/PPU
    camera.clip_end=500
    scene.camera=view
    oblique=bpy.data.cameras.new('Tông môn • góc nhìn nghiêng')
    gameplay=bpy.data.objects.new(oblique.name,oblique)
    scene.collection.objects.link(gameplay)
    gameplay.location=(84,-216,139)
    gameplay.rotation_euler=(Vector((0,0,1))-gameplay.location).to_track_quat('-Z','Y').to_euler()
    oblique.type='ORTHO'
    oblique.ortho_scale=249
    oblique.clip_end=600
    axes=collection('06 • Repères export Unity')
    for name, location in [('Axis Origin',(0,0,0)),('Axis East',(10,0,0)),
                           ('Axis North',(0,10,0)),('Axis Up',(0,0,10))]:
        marker=bpy.data.objects.new(name,None)
        axes.objects.link(marker)
        marker.location=location
        marker.empty_display_size=.5
    sun=bpy.data.lights.new('Nắng',type='SUN')
    sun.energy=2.35
    sun.angle=.19
    light=bpy.data.objects.new('Nắng',sun)
    scene.collection.objects.link(light)
    light.rotation_euler=Vector((.46,.52,-.76)).to_track_quat('-Z','Y').to_euler()
    world=bpy.data.worlds.new('Ánh sáng trời')
    world.use_nodes=True
    world.node_tree.nodes['Background'].inputs[0].default_value=(.55,.62,.72,1)
    world.node_tree.nodes['Background'].inputs[1].default_value=.4
    scene.world=world
    scene.view_settings.view_transform='Standard'
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.cycles.samples=10
    scene.cycles.use_denoising=True
    scene.render.resolution_x=WIDTH
    scene.render.resolution_y=HEIGHT
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.region_3d.view_perspective='CAMERA'
                area.spaces.active.shading.color_type='VERTEX'
    return scene, view, gameplay


def bake_ground_shadow(scene, destination):
    shadow = bpy.data.scenes.new('Ground shadow bake')
    shadow.collection.objects.link(scene.camera)
    shadow.camera = scene.camera
    black = bpy.data.materials.new('Shadow silhouette')
    black.use_nodes = True
    nodes = black.node_tree.nodes
    emission = nodes.new('ShaderNodeEmission')
    emission.inputs['Color'].default_value = (0, 0, 0, 1)
    black.node_tree.links.new(emission.outputs[0], nodes.get('Material Output').inputs['Surface'])
    vertices, faces = [], []
    for obj in scene.objects:
        if obj.type != 'MESH' or obj.name.startswith(('Pavement', 'Hồ sân')):
            continue
        indices = len(vertices)
        for vertex in obj.data.vertices:
            x, y, z = obj.matrix_world @ vertex.co
            vertices.append((x + .46/.76*z, y + .52/.76*z, .32 + z*.0005))
        faces.extend(tuple(indices+i for i in face.vertices) for face in obj.data.polygons)
    mesh = bpy.data.meshes.new('Projected silhouettes')
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(black)
    silhouette = bpy.data.objects.new(mesh.name, mesh)
    shadow.collection.objects.link(silhouette)
    shadow.render.engine = 'CYCLES'
    shadow.cycles.samples = 8
    shadow.render.film_transparent = True
    shadow.render.resolution_x, shadow.render.resolution_y = WIDTH, HEIGHT
    shadow.render.resolution_percentage = 100
    shadow.render.image_settings.file_format = 'PNG'
    shadow.render.image_settings.color_mode = 'RGBA'
    shadow.render.filepath = str(destination)
    bpy.ops.render.render(scene=shadow.name, write_still=True)


def export_unity(scene, destination):
    # Unity assigns its vertex-color shader after import. Keep Blender materials in the .blend.
    for mesh in {obj.data for obj in scene.objects if obj.type == 'MESH'}:
        mesh.materials.clear()
        mesh.polygons.foreach_set('material_index', [0] * len(mesh.polygons))
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(destination),object_types={'MESH','EMPTY'},
                             axis_forward='-Z',axis_up='Y',colors_type='LINEAR',bake_anim=False,
                             use_custom_props=True)


if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    project=Path(args[0]).resolve()
    unity_model=project/'Assets/Resources/Fortress'
    unity_model.mkdir(parents=True,exist_ok=True)
    if '--houses-only' in args or '--export-only' in args:
        scene=bpy.context.scene
        plan_camera=scene.objects['Bản đồ 65°']
        gameplay=scene.objects['Tông môn • góc nhìn nghiêng']
    else:
        scene, plan_camera, gameplay=configure(project)
    houses = install_houses(project,scene)
    if '--export-only' in args:
        for house in houses:
            encode_unity_house_tiles(house)
        export_unity(scene, unity_model/'ThanhTriBaVong.fbx')
        sys.exit(0)
    scene.camera=gameplay
    scene.render.filepath='//../../Assets/Resources/Fortress/ThanhTriOverview.png'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(project/'Tools/Blender/ThanhTriBaVong.blend'))
    if '--preview' in args:
        target=Vector((-3,13,1.2))
        direction=Vector((21,-54,34.5)).normalized()
        gameplay.location=target+direction*124
        gameplay.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        gameplay.data.ortho_scale=130
        scene.cycles.samples=5
        preview=project.parent/'outputs/thanh-tri-blender/ThanhTri-NhaCo-Vinish.png'
        preview.parent.mkdir(parents=True,exist_ok=True)
        scene.render.filepath=str(preview)
        bpy.ops.render.render(write_still=True)
    scene.camera=plan_camera
    scene.render.filepath=str(unity_model/'ThanhTriOverview.png')
    bpy.ops.render.render(write_still=True)
    bake_ground_shadow(scene, unity_model/'FortressShadow.png')
    for house in houses:
        encode_unity_house_tiles(house)
    export_unity(scene, unity_model/'ThanhTriBaVong.fbx')
