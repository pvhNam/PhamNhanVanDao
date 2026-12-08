"""Design the walking network and the surface atlas shared by Blender and Unity."""
import math

import bpy
import numpy as np


# Route coordinates follow the colliders in the south-up gameplay plan.
ROUTES = (
    ('Trục nghi lễ', 43, 'road', ((724,1084),(724,686))),
    ('Đường cổng bắc', 26, 'road', ((724,3),(724,276))),
    ('Đường vòng Tạp Dịch', 23, 'road', ((171,962),(149,936),(149,139),(173,106),(1258,106),
        (1283,135),(1283,932),(1261,962),(171,962))),
    ('Đường vòng Ngoại Môn', 13, 'road', ((251,851),(202,814),(202,279),(271,224),
        (1183,224),(1245,280),(1245,815),(1195,849),(775,849),(766,841),
        (680,841),(671,849),(251,851))),
    ('Lối ngang khu ở Ngoại Môn', 17, 'road', ((205,652),(380,652))),
    ('Lối ngang khu học tập', 17, 'road', ((1068,652),(1243,652))),
    ('Khu ở Ngoại Môn', 20, 'road', ((306,652),(306,608))),
    ('Khu học tập', 20, 'road', ((1151,652),(1151,610))),
    ('Sân luyện võ', 21, 'road', ((375,849),(375,811))),
    ('Nhà Luyện Đan', 20, 'road', ((585,849),(585,806))),
    ('Vạn Khí Các', 19, 'road', ((870,849),(870,811))),
    ('Nhà trưởng lão Ngoại Môn', 19, 'road', ((1082,849),(1082,805))),
    ('Đường ngang trước Nội Môn', 13, 'road', ((470,710),(505,709),(724,709),(957,709),(988,710))),
    ('Lối phía tây Nội Môn', 14, 'road', ((506,849),(501,819),(501,728),(505,709))),
    ('Lối phía đông Nội Môn', 14, 'road', ((955,849),(956,771),(957,709))),
    ('Nhà Chân Truyền', 17, 'road', ((470,710),(470,650))),
    ('Khu ở Nội Môn', 18, 'road', ((988,710),(988,608))),
    ('Lối Sân Triệu Tập sang Khu Trưởng Lão', 14, 'road', ((581,523),(507,523))),
    ('Lối Sân Triệu Tập sang Khu ở Nội Môn', 13, 'road', ((875,541),(931,541))),
    ('Lối phía bắc Thánh Điện', 15, 'road', ((448,296),(475,282),(954,282),(990,299))),
    ('Nhà Tạp Dịch tây bắc', 13, 'road', ((149,325),(95,325),(95,315))),
    ('Nhà Tạp Dịch phía tây', 13, 'road', ((149,740),(98,740),(98,732))),
    ('Nhà Tạp Dịch tây nam', 13, 'road', ((149,924),(119,924),(119,920))),
    ('Nhà Tạp Dịch đông bắc', 13, 'road', ((1283,304),(1326,304),(1326,290))),
    ('Nhà Tạp Dịch phía đông', 13, 'road', ((1283,618),(1331,618),(1331,606))),
    ('Nhà Tạp Dịch đông nam', 13, 'road', ((1199,962),(1199,953))),
)


def near_route(x, y, margin=0):
    for _,width,_,coords in ROUTES:
        for (ax,ay),(bx,by) in zip(coords,coords[1:]):
            dx,dy = bx-ax,by-ay
            t=max(0,min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)))
            if (x-ax-t*dx)**2+(y-ay-t*dy)**2 < (width/2+margin)**2:
                return True
    return False


def atlas(path, grass_reference):
    """Create a seamless 4×2 atlas with stone, brick, meander trim and a lotus seal."""
    size = 512
    v, u = np.mgrid[0:size, 0:size] / size
    random = np.random.default_rng(417)

    def noise(period):
        grid = random.random((period,period))
        x,y = u*period,v*period
        i,j = x.astype(int),y.astype(int)
        tx,ty=x-i,y-j
        tx,ty=tx**2*(3-2*tx),ty**2*(3-2*ty)
        i1,j1=(i+1)%period,(j+1)%period
        a=grid[j,i]*(1-tx)+grid[j,i1]*tx
        b=grid[j1,i]*(1-tx)+grid[j1,i1]*tx
        return (a*(1-ty)+b*ty)*2-1

    broad, chips, grain = noise(7), noise(53), noise(153)
    grit = .011*grain+.014*chips

    def masonry(rows, columns, offset_amount, depth):
        yy = v*rows + .018*noise(9)+.012*chips
        row = np.floor(yy)
        phase=row%rows
        offsets=offset_amount*(phase%2)+.1*np.sin(math.tau*phase/rows)
        xx=u*columns+offsets+.027*noise(11)+.012*chips
        col=np.floor(xx)
        y,x=yy-row,xx-col
        nearest=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))
        crack=np.clip((.024-nearest)/.016,0,1)
        rim=np.exp(-((nearest-.033)/.014)**2)
        block=np.sin(phase*7.27+(col%columns)*3.13)
        return np.clip(.94-depth*crack+.028*rim+.034*block+.023*broad+grit,0,1)

    def ink(mask, a, b, width):
        x1,y1=a
        x2,y2=b
        t=np.clip(((u-x1)*(x2-x1)+(v-y1)*(y2-y1))/((x2-x1)**2+(y2-y1)**2),0,1)
        dist=(u-x1-t*(x2-x1))**2+(v-y1-t*(y2-y1))**2
        return np.minimum(mask,np.clip((np.sqrt(dist)-width)*size,0,1))

    fret=np.ones_like(u)
    turns=((0,.21),(.78,.21),(.78,.80),(.20,.80),(.20,.42),(.58,.42),
           (.58,.60),(.40,.60))
    for a,b in zip(turns,turns[1:]):
        fret=ink(fret,a,b,.037)
    fret=ink(fret,(0,.91),(1,.91),.016)
    fret=ink(fret,(0,.09),(1,.09),.016)
    fret=np.clip(.69+.25*fret+.018*broad+grit,0,1)

    dx,dy=u-.5,v-.5
    radius=np.hypot(dx,dy)
    theta=np.arctan2(dy,dx)
    ring=np.minimum(np.abs(radius-.463),np.abs(radius-.426))<.006
    ring |= (np.abs(radius-.387)<.004)
    petals=np.abs(radius-(.196+.106*np.cos(8*theta)))<.006
    petals |= (np.abs(radius-(.105+.042*np.cos(8*theta+math.pi)))<.004)
    beading=(np.cos(theta*40)>.48)&(np.abs(radius-.446)<.009)
    seal=np.clip(np.where(ring|petals|beading,.53,.91)+.025*broad+grit,0,1)

    brushed=np.clip(.94+.028*broad+.018*noise(23)+grit,0,1)
    meadow=.89+.094*noise(4)+.061*noise(11)+.022*noise(34)+.015*grain
    if grass_reference.is_file():
        scan=bpy.data.images.load(str(grass_reference))
        scan.scale(size,size)
        scan_pixels=np.empty(size*size*4,np.float32)
        scan.pixels.foreach_get(scan_pixels)
        rgb=scan_pixels.reshape(size,size,4)[:,:,:3]
        luma=np.einsum('ijk,k->ij',rgb,[.2126,.7152,.0722])
        micro=np.clip((luma-np.median(luma))/max(np.std(luma),.01),-2,2)
        pixels_3x=np.arange(size)*3%size
        meadow+=.047*micro[np.ix_(pixels_3x,pixels_3x)]
        bpy.data.images.remove(scan)
    meadow=np.clip(meadow,0,1)
    tiles=(np.ones_like(u),masonry(7,5,.37,.19),masonry(8,5,.47,.14),
           fret,seal,masonry(5,4,.16,.185),brushed,meadow)
    pixels=np.ones((size*2,size*4,4),np.float32)
    for i,tile in enumerate(tiles):
        x,y=i%4*size,i//4*size
        pixels[y:y+size,x:x+size,:3]=tile[:,:,None]
    image=bpy.data.images.new('Đá cổ • hồi văn và hoa sen',width=size*4,height=size*2)
    image.colorspace_settings.name='Non-Color'
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw=str(path)
    image.file_format='PNG'
    image.save()
    image.pack()
    return image


def material_nodes(material, image):
    """Read the same two UV streams as FortressMesh.shader."""
    nodes, links = material.node_tree.nodes, material.node_tree.links
    tint = nodes.new('ShaderNodeVertexColor')
    tint.layer_name = 'SectColor'
    texcoord = nodes.new('ShaderNodeUVMap')
    texcoord.uv_map = 'FortressUV'
    cell = nodes.new('ShaderNodeUVMap')
    cell.uv_map = 'FortressTile'
    repeat = nodes.new('ShaderNodeVectorMath')
    repeat.operation = 'FRACTION'
    links.new(texcoord.outputs['UV'], repeat.inputs[0])
    scale = nodes.new('ShaderNodeVectorMath')
    scale.operation = 'MULTIPLY'
    scale.inputs[1].default_value = (.246,.492,1)
    links.new(repeat.outputs[0], scale.inputs[0])
    index = nodes.new('ShaderNodeVectorMath')
    index.operation = 'ADD'
    links.new(scale.outputs[0], index.inputs[0])
    links.new(cell.outputs['UV'], index.inputs[1])
    inset = nodes.new('ShaderNodeVectorMath')
    inset.operation = 'ADD'
    inset.inputs[1].default_value = (.002,.004,0)
    links.new(index.outputs[0], inset.inputs[0])
    tex = nodes.new('ShaderNodeTexImage')
    tex.image = image
    links.new(inset.outputs[0], tex.inputs['Vector'])
    mix = nodes.new('ShaderNodeMixRGB')
    mix.blend_type = 'MULTIPLY'
    mix.inputs[0].default_value = 1
    links.new(tint.outputs['Color'], mix.inputs[1])
    links.new(tex.outputs['Color'], mix.inputs[2])
    bsdf = nodes.get('Principled BSDF')
    bsdf.inputs['Roughness'].default_value = .84
    links.new(mix.outputs[0], bsdf.inputs['Base Color'])
