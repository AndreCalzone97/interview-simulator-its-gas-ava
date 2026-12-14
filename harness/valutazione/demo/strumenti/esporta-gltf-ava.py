# Esporta gli asset del gruppo AVA (cartella ava/blender) in glTF binario (.glb) per la scena 3D del simulatore web.
# Uso Blender come libreria Python (pacchetto "bpy" 5.x, perché i file .blend di AVA sono salvati con Blender 5):
#   pip install bpy==5.1.2
#   python harness/valutazione/demo/strumenti/esporta-gltf-ava.py harness/valutazione/demo/Valutazione.Web/wwwroot/3d
# Non modifico i file di AVA: li apro, tolgo ciò che glTF non porta (luci area) e scrivo i .glb nella cartella indicata.
import bpy, sys, os
D=os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..", "ava", "blender") + os.sep
O=os.path.abspath(sys.argv[-1])
bpy.ops.wm.open_mainfile(filepath=D+"ufficio_colloquio2.blend")
for o in [o for o in bpy.data.objects if o.type=="LIGHT"]: bpy.data.objects.remove(o)
# I legni sono procedurali (rumore + rampa di colore) e glTF non li porta: uso il colore medio della rampa.
for m in bpy.data.materials:
    if not m.node_tree: continue
    for nd in m.node_tree.nodes:
        if nd.type=="BSDF_PRINCIPLED" and nd.inputs["Base Color"].is_linked:
            src=nd.inputs["Base Color"].links[0].from_node
            if src.type=="VALTORGB":
                el=src.color_ramp.elements; media=[sum(e.color[i] for e in el)/len(el) for i in range(3)]
                m.node_tree.links.remove(nd.inputs["Base Color"].links[0]); nd.inputs["Base Color"].default_value=(*media,1)
bpy.ops.export_scene.gltf(filepath=O+"/ufficio.glb", export_format="GLB", export_cameras=True, export_lights=False, export_apply=True, export_animations=False)
bpy.ops.wm.open_mainfile(filepath=D+"Sit.blend")
for o in [o for o in bpy.data.objects if o.type in ("LIGHT","CAMERA")]: bpy.data.objects.remove(o)
nomi={"mixamo.com":"camminata","mixamo.com.001":"alzarsi"}
for a in bpy.data.actions:
    if a.name in nomi: a.name=nomi[a.name]; a.use_fake_user=True
arm=bpy.data.objects["Armature"]; arm.name="Recruiter"
bpy.data.objects["Cube.003"].name="Recruiter_Corpo"
bpy.ops.export_scene.gltf(filepath=O+"/recruiter.glb", export_format="GLB", export_cameras=False, export_lights=False, export_animations=True, export_animation_mode="ACTIONS", export_force_sampling=True, export_optimize_animation_size=True)
print("FATTO", [a.name for a in bpy.data.actions])
