"""Regenerate the architecture plate after changing its geometry or layer colors."""
from pathlib import Path

svg = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 640 462" fill="none"><defs><pattern id="dots" width="12" height="12" patternUnits="userSpaceOnUse"><circle cx="1" cy="1" r=".7" fill="#bcb5be"/></pattern></defs><rect x="10" y="9" width="620" height="443" fill="url(#dots)" opacity=".65"/>']


def iso(x, y, z):
    return f"{321 + (x-y)*1.12:.1f},{307 + (x+y)*.48-z:.1f}"


def line(a, b, color, width=1, dash=""):
    svg.append(f'<path d="M{a}L{b}" stroke="{color}" stroke-width="{width}" stroke-dasharray="{dash}"/>')


def face(points, fill):
    svg.append(f'<polygon points="{" ".join(points)}" fill="{fill}" stroke="#302938" stroke-linejoin="round"/>')


def block(x, y, w, h, z, depth, colors):
    a, b = iso(x,y,z), iso(x+w,y,z)
    c, d = iso(x+w,y+h,z), iso(x,y+h,z)
    face([d,c,iso(x+w,y+h,z-depth),iso(x,y+h,z-depth)], colors[1])
    face([b,c,iso(x+w,y+h,z-depth),iso(x+w,y,z-depth)], colors[2])
    face([a,b,c,d], colors[0])


for x,y in [(12,10),(626,10),(12,449),(626,449)]:
    line(f"{x-4},{y}", f"{x+4},{y}", "#827d83")
    line(f"{x},{y-4}", f"{x},{y+4}", "#827d83")

layers = [(0,("#343139","#242228","#514b58"),"#756e7b","#cfbeff"),
          (76,("#e5e0e9","#b4afbc","#c8c3d0"),"#bbb4c5","#786093"),
          (154,("#ad99ff","#8165d5","#664db4"),"#8c74c9","#564074")]
routes = [[(-67,-56),(-15,-56),(-15,26),(53,26)],
          [(-65,48),(-38,48),(-38,-16),(34,-16),(34,-44)],
          [(5,66),(58,66),(58,-60)]]
for z,colors,grid,trace in layers:
    block(-98,-98,196,196,z,12,colors)
    for n in range(-94,98,4):
        line(iso(n,98,z-1),iso(n,98,z-11),grid,.8)
        line(iso(98,n,z-1),iso(98,n,z-11),grid,.8)
    for n in range(-84,98,14):
        line(iso(n,-98,z),iso(n,98,z),grid,.55)
        line(iso(-98,n,z),iso(98,n,z),grid,.55)
    for route in routes:
        points = " ".join(iso(x,y,z) for x,y in route)
        svg.append(f'<polyline points="{points}" stroke="{trace}" stroke-width="2"/>')
        for x,y in (route[0],route[-1]):
            cx,cy = iso(x,y,z).split(",")
            svg.append(f'<ellipse cx="{cx}" cy="{cy}" rx="4" ry="2.3" fill="{trace}"/>')
    for x,y,w,h in [(-76,-60,25,20),(19,-52,29,25),(-72,37,28,24),(30,18,24,24)]:
        block(x,y,w,h,z+8,8,({0:"#93899c",76:"#faf7fb",154:"#dacdff"}[z],colors[1],colors[2]))
    if z < 154:
        for x,y in [(-94,90),(92,90),(90,-92)]:
            line(iso(x,y,z+1),iso(x,y,z+64),"#776a80",1,"3 4")

for x,y,label,direction in [(448,111,"API",1),(117,236,"APPLICATION",-1),(520,307,"DOMAIN",1)]:
    end = x + direction*90
    anchor = "end" if direction==1 else "start"
    svg.append(f'<path d="M{x} {y}l{direction*26} -16h{direction*64}" stroke="#655d6d"/><circle cx="{x}" cy="{y}" r="2.7" fill="#433a4a"/><text x="{end}" y="{y-23}" text-anchor="{anchor}" font-family="Consolas,monospace" font-size="11" letter-spacing="1.2" fill="#443e49">{label}</text>')
asset = Path(__file__).resolve().parents[1] / "assets/layers.svg"
asset.write_text("\n".join(svg + ["</svg>"]),encoding="utf-8")

