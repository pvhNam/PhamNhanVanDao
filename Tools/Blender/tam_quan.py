"""Tam quan phía nam Thanh Huyền Tông. Local origin on the centre threshold, metres."""
import math
import os
from pathlib import Path

import bpy
from mathutils import Matrix
import sect_assets as A
import sect_kit as K
from sect_kit import box, tube, cyl, sphere


def inscription(material):
    """Raised Vietnamese lettering, converted to geometry before instancing."""
    fonts = [os.getenv("TONG_MON_FONT"), "C:/Windows/Fonts/timesbd.ttf",
             "/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf",
             "/System/Library/Fonts/Supplemental/Times New Roman Bold.ttf"]
    font = next((f for f in fonts if f and Path(f).is_file()), None)
    if not font:
        raise RuntimeError("Đặt TONG_MON_FONT trỏ tới phông chữ có hỗ trợ tiếng Việt.")
    face = bpy.data.curves.new("Hoành phi", "FONT")
    face.font = bpy.data.fonts.load(font, check_existing=True)
    face.align_x, face.align_y = "CENTER", "CENTER"
    face.body = "THANH HUYỀN TÔNG"
    face.space_character = 1.02
    face.extrude, face.bevel_depth, face.bevel_resolution = .018, .007, 2
    obj = bpy.data.objects.new("Chữ nổi", face)
    K.scene.collection.objects.link(obj)
    deps = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(deps))
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.curves.remove(face)
    lo = [min(v.co[i] for v in mesh.vertices) for i in range(2)]
    hi = [max(v.co[i] for v in mesh.vertices) for i in range(2)]
    for v in mesh.vertices:
        u, w, d = v.co
        v.co = (4.14*((u-lo[0])/(hi[0]-lo[0])-.5), -1.025-d,
                5.93+.66*((w-lo[1])/(hi[1]-lo[1])-.5))
    mesh.materials.append(material)
    mesh.update()
    letters = bpy.data.objects.new("Thanh Huyền Tông • đại tự", mesh)
    K.scene.collection.objects.link(letters)
    K.S.objs.append(letters)


def main_gate():
    first, lights = len(K.S.objs), len(K.S.lights)
    stone, foot = K.STONE_LIGHT(), K.STONE()
    marble = K.simple((.63,.62,.56), .76, grain=.21, grain_scale=10, name="Cẩm thạch")
    ridge = A.RIDGE_TEAL()
    glaze = K.roof_tiles(*K.ROOF_TEAL)
    jade = K.simple((.025,.17,.158), .35, coat=.32, grain=.12, name="Ngọc bích")
    blue = K.simple((.022,.041,.061), .44, grain=.1, name="Sơn then")
    bronze = K.simple((.81,.45,.13), .38, metal=.48, name="Đồng thếp")
    gilt = K.emissive((.94,.59,.18), (1,.55,.17), .45, name="Chữ son thếp vàng")
    cinnabar = K.LACQUER()

    def diamond(x,y,z,w,h,mat):
        K.add_mesh("Trám", [(x-w,y,z),(x,y,z-h),(x+w,y,z),(x,y,z+h),(x,y-.045,z)],
                   [(k,(k+1)%4,4) for k in range(4)],mat)

    def cloud(x,y,z,scale,mat):
        # Paired ruyi scrolls with a curled head and a tapered tail.
        for s in (-1,1):
            pts=[(0,-.08),(.13,-.14),(.29,-.12),(.45,.02),(.53,.035)]
            for i in range(19):
                a=-.8+i*.33
                r=.205*(1-i/23)
                pts.append((.27+r*math.cos(a),.068+r*math.sin(a)))
            tube("Vân như ý", [(x+s*u*scale,y,z+v*scale) for u,v in pts], .023*scale, mat,
                 taper=[.6,1,1.3,1,.45]+[1.0-i*.036 for i in range(19)])

    def post(x,primary,inner=False):
        w,depth,h,cy=(1.13,1.36,6.91,-.18) if primary else (1.02,1.36,4.42,-.45)
        if inner:
            w, depth, cy = .74, 1.11, -.17
        y=cy-depth/2
        for k,(z,t,over,mat) in enumerate([(.105,.21,.48,foot),(.26,.10,.40,stone),
                 (.54,.47,.25,marble),(.82,.11,.40,stone),(.93,.12,.19,marble),
                 (h-.43,.12,.18,bronze),(h-.28,.21,.32,marble),(h-.10,.15,.51,stone)]):
            box("Bệ và đấu trụ "+str(k),(x,cy,z),(w+over,depth+over,t),mat,bevel=.022)
        box("Cột đá",(x,cy,h/2),(w,depth,h),marble,bevel=.055)
        top=4.71 if primary else 3.24
        mid=(1.12+top)*.5
        box("Nẹp đồng",(x,y-.015,mid),(w*.70,.04,top-1.12),bronze)
        box("Diềm bích",(x,y-.045,mid),(w*.60,.04,top-1.24),jade)
        for sign in (-1,1):
            z=mid+sign*(top-1.79)*.5
            diamond(x,y-.08,z,.19,.235,bronze)
            diamond(x,y-.132,z,.093,.12,ridge)
            tube("Chỉ vàng",[(x,y-.08,z-sign*.19),(x,y-.08,mid)],.012,bronze)
        diamond(x,y-.09,mid,.24,.31,bronze)
        diamond(x,y-.14,mid,.13,.18,marble)
        cloud(x,y-.15,.53,.65 if inner else .84,stone)
        box("Đai trụ",(x,cy,top+.14),(w+.12,depth+.13,.15),stone)
        for sx in (-1,1):
            box("Gân cột",(x+w*.425*sx,y,mid),(.047,.055,top-1.10),stone)
        if primary:
            cloud(x,y-.07,5.40,.83,bronze)
            diamond(x,y-.085,5.97,.23,.29,jade)
        K.footprint_rect(x,cy,(w+.48)/2,(depth+.48)/2)

    def bracket(x,y,z,sign,size):
        # Carved spandrel between the lintel and the face of the pier.
        contour=[(0,0),(1,0),(1,-.12),(.81,-.155),(.55,-.255),(.36,-.41),
                 (.22,-.60),(.14,-.82),(.11,-1),(0,-1)]
        pts=[(x+sign*u*size,b,z+v*size) for b in (y,y+.76) for u,v in contour]
        n=len(contour)
        faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
        faces.extend((j,(j+1)%n,n+(j+1)%n,n+j) for j in range(n))
        if sign<0:
            faces=[tuple(reversed(f)) for f in faces]
        K.add_mesh("Kẻ hiên",pts,faces,marble,bevel=.018)
        tube("Gờ chạm",[(x+sign*u*size,y-.009,z+v*size) for u,v in contour[2:-1]],.027,stone)
        diamond(x+sign*.20*size,y-.018,z-.19*size,.085*size,.105*size,bronze)

    def canopy(x,half,run,top,eave,lift):
        center=abs(x)<.1
        ix=half-(1.45 if center else 1.0)
        surface=K.hip_roof("Ngói lưu ly",(x,0),(ix,.055),(half,run),top,eave,glaze,
                           lift=lift,flare=.18,steep=2.1,thickness=.15,fascia=cinnabar,
                           ridge=ridge,ridge_ends=bronze,rows=16,per_unit=10)
        for j in (0,2):
            for shift,r,mat in [(.0,.067,ridge),(-.115,.026,bronze)]:
                edge=[surface(j,k/80,1) for k in range(81)]
                tube("Diềm mái",[(u,v,w+shift) for u,v,w in edge],r,mat)
            # Actual barrel caps catch the light on the individually fluted roof.
            count=round(2*ix/.21)
            for i in range(1,count):
                r=i/count
                line=[surface(j,r,k/16) for k in range(17)]
                tube("Ngói ống",[(u,v,w+.015) for u,v,w in line],.036,ridge)
        box("Sống nóc",(x,0,top+.06),(2*ix,.26,.19),ridge)
        for s in (-1,1):
            xx=x+ix*s
            for k in range(3):
                tube("Đuôi phượng",[(xx+s*u,0,top+v+.083*k) for u,v in
                     [(-.46,.06),(-.16,.13),(.04,.20),(.19,.36),(.21,.57)]],
                     .09-k*.015,jade if k<2 else bronze,taper=[1,1.25,1.08,.63,.12])
            sphere("Nạm ngọc",(xx,-.125,top+.23),.103,bronze)
            tip=surface(0,(s+1)/2,1)
            tube("Mỏ đao",[(tip[0]+s*u,tip[1],tip[2]+v) for u,v in
                 [(-.38,-.18),(-.14,-.085),(.02,.04),(.105,.24),(.065,.38)]],
                 .082,jade,taper=[.55,.85,1.1,.76,.12])
        if center:
            cyl("Đài sen",(0,0),.35,top+.08,top+.28,bronze,r_top=.23)
            sphere("Minh châu",(0,0,top+.47),.226,K.JADE())
            cyl("Bảo đỉnh",(0,0),.125,top+.64,top+.96,bronze,r_top=.01)

    # Three clear passages, with a second, shorter pair of piers behind the first.
    for s in (-1,1):
        post(s*2.91,True)
        post(s*4.04,False,True)
        post(s*7.65,False)
        box("Đá liên trụ",(s*3.56,0,2.10),(.38,.84,4.2),stone,bevel=.02)
        cx=s*5.84
        box("Xà cổng bên",(cx,0,3.88),(4.43,1.16,1.17),marble)
        box("Trán vòm",(cx,-.60,3.87),(3.10,.09,.76),stone)
        box("Phù điêu",(cx,-.66,3.87),(2.95,.055,.61),marble)
        cloud(cx,-.722,3.85,1.24,stone)
        for side in (-1,1):
            diamond(cx+side*1.06,-.726,3.87,.15,.19,bronze)
        bracket(s*4.39,-.55,3.33,s,.70)
        bracket(s*7.15,-.55,3.33,-s,.81)
        bracket(s*2.37,-.72,5.04,-s,1.05)
        box("Bậu cửa phụ",(cx,0,.036),(2.97,1.07,.072),stone)
        canopy(s*5.88,2.80,1.24,6.00,4.90,.71)
        A.hanging_lantern("Đèn nghênh khách",s*4.22,-1.14,4.87,.205,drop=.55,light=False)
        K.night_light((s*4.22,-1.14,4.166),(1,.45,.2),1.2,3.19)
    box("Bậu chính",(0,0,.05),(4.33,1.24,.10),stone)
    box("Đại xà",(0,0,5.99),(5.82,1.55,1.93),marble)
    box("Gờ ngọc",(0,0,5.09),(5.90,1.73,.16),stone)
    box("Khung hoành phi",(0,-.815,5.99),(4.87,.20,1.54),bronze,bevel=.042)
    box("Bảng gỗ",(0,-.916,5.99),(4.64,.12,1.34),blue,bevel=.025)
    for s in (-1,1):
        box("Chỉ",(0,-.99,5.99+s*.586),(4.44,.04,.035),bronze)
        box("Chỉ",(s*2.20,-.99,5.99),(.035,.04,1.19),bronze)
        for t in (-1,1):
            diamond(s*2.12,-1.015,5.99+t*.50,.095,.095,bronze)
    inscription(gilt)
    for x,l,z,n in [(0,7.43,6.91,15),(-5.84,4.94,4.41,9),(5.84,4.94,4.41,9)]:
        box("Hoành",(x,0,z),(l,1.28,.18),cinnabar)
        box("Xà ngọc",(x,0,z+.28),(l+.19,1.48,.22),jade)
        for k in range(n):
            xx=x+l*((k+.5)/n-.5)
            box("Đấu",(xx,0,z+.13),(.24,1.73,.23),blue)
            box("Củng",(xx,-.905,z+.13),(.16,.12,.145),bronze)
    canopy(0,4.47,1.55,9.08,7.41,.95)
    # Compensate for the elevation of the orthographic camera without
    # enlarging the walkable footprint or moving lights into the lintels.
    height = 1.26
    for obj in K.S.objs[first:]:
        obj.matrix_world = Matrix.Diagonal((1,1,height,1)) @ obj.matrix_world
    for light in K.S.lights[lights:]:
        light["pos"][2] *= height
