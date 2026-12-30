"""Run in Blender on the edited WPN006.blend, retaining joint-local mesh origins."""
import bpy, struct, io
from pathlib import Path

def pack(out,name):
    mesh=bpy.data.objects[name].data
    key=name.encode()
    out.write(bytes([len(key)])+key)
    count=len(mesh.polygons)*4
    assert 0<count<65536
    out.write(struct.pack('<ii',count,count))
    for f in mesh.polygons:
        assert len(f.vertices)==4 and f.area>1e-12
        for v in f.vertices:
            out.write(struct.pack('<6f',*mesh.vertices[v].co,*f.normal)+bytes.fromhex(mesh.materials[f.material_index]['photon_rgba']))
    out.write(struct.pack('<%dH'%count,*range(count)))

def export_photon():
    out=io.BytesIO()
    for side in ('.L','.R'):
        for part in ('Forearm','Hand'):
            pack(out,part+side)
        for digit in ('Index','Middle','Ring','Little','Thumb'):
            for number in range(1,3 if digit=='Thumb' else 4):
                pack(out,f'{digit}.{number:02d}{side}')
    target=Path(__file__).resolve().parents[2]/'SkyportUnity/Assets/Resources/WPN006Mesh.bytes'
    target.write_bytes(out.getvalue())

export_photon()
