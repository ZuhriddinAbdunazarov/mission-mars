# Mission Mars: give the astronaut model (AstronautJJ.fbx, no skeleton) a real skeleton with smooth skin weights.
# Run:  blender.exe -b --factory-startup -P rig_astronaut.py -- <in.fbx> <out.fbx>
# The bones have the SAME names and the SAME joint spots the game used before (AstroRig.cs), so the game code stays the same:
# it only stops guessing the weights and uses Blender's "automatic weights" (heat diffusion), which bend hips, knees
# and shoulders smoothly. The model stays in its A-pose; the game turns it into the T-pose itself.
import bpy, sys, mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst = argv[0], argv[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
print("RIG meshes", len(meshes), "verts", sum(len(o.data.vertices) for o in meshes))
# one object, transforms applied (so the weights are computed in real space)
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if len(meshes) > 1: bpy.ops.object.join()
body = bpy.context.view_layer.objects.active; body.name = "AstronautBody"
# drop empty helper nodes the import made
for o in list(bpy.context.scene.objects):
    if o.type == 'EMPTY': bpy.data.objects.remove(o, do_unlink=True)

# Blender's heat weighting fails on tiny models (this one is 1 unit tall): work 10x bigger (the game rescales it anyway)
body.scale = (10, 10, 10)
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active = body
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
vs = [v.co for v in body.data.vertices]
minz = min(v.z for v in vs); maxz = max(v.z for v in vs); H = maxz - minz
# which way does he face? The BACKPACK sticks out far behind the chest; the boot TOES stick out in front.
chest = [v.y for v in vs if minz + .6 * H < v.z < minz + .78 * H and abs(v.x) < .12 * H]
feet = [v.y for v in vs if v.z < minz + .04 * H]
back = max(chest) if max(chest) > -min(chest) else min(chest)       # the far side at chest height = the backpack
toes = sum(feet) / len(feet)
print(f"RIG height {H:.3f} feet z {minz:.3f} chest y {min(chest):.3f}..{max(chest):.3f} backpack at y {back:.3f}, feet mean y {toes:.3f}")
fy = 1.0 if back > 0 else -1.0  # 1: backpack at +Y, so he faces -Y (Blender's usual front)

# joint spots, measured from this model (AstroRig.cs): Unity space, 1 unit tall, +X = astronaut's right, +Z = front
J = dict(Hips=(0, .50, .04), Spine=(0, .57, .04), Chest=(0, .66, .04), Neck=(0, .80, .03), Head=(0, .85, .04), Top=(0, 1.0, .04),
         Shoulder=(.06, .74, .04), UpperArm=(.19, .735, .045), Elbow=(.245, .625, .075), Wrist=(.29, .52, .11), HandTip=(.325, .43, .125),
         Hip=(.085, .47, .04), Knee=(.10, .27, .06), Ankle=(.115, .08, .035), Toes=(.125, .02, .12), ToeTip=(.128, .01, .16))
def P(name, side=1):
    x, y, z = J[name]; x *= side
    # Unity -> Blender (facing -Y): x -> -x, z (front) -> -y, y (up) -> z. Facing +Y: both x and y turn around.
    return mathutils.Vector((-x * H * fy, -z * H * fy, minz + y * H))

arm = bpy.data.armatures.new("Armature"); rig = bpy.data.objects.new("Armature", arm)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.edit_bones
def B(name, a, b, parent=None):
    e = eb.new(name); e.head = a; e.tail = b
    if parent: e.parent = eb[parent]
    return e
B("Hips", P("Hips"), P("Spine")); B("Spine", P("Spine"), P("Chest"), "Hips"); B("Chest", P("Chest"), P("Neck"), "Spine")
B("Neck", P("Neck"), P("Head"), "Chest"); B("Head", P("Head"), P("Top"), "Neck")
for side, pre in ((-1, "Left"), (1, "Right")):
    B(pre + "Shoulder", P("Shoulder", side), P("UpperArm", side), "Chest")
    B(pre + "UpperArm", P("UpperArm", side), P("Elbow", side), pre + "Shoulder")
    B(pre + "LowerArm", P("Elbow", side), P("Wrist", side), pre + "UpperArm")
    B(pre + "Hand", P("Wrist", side), P("HandTip", side), pre + "LowerArm")
    B(pre + "UpperLeg", P("Hip", side), P("Knee", side), "Hips")
    B(pre + "LowerLeg", P("Knee", side), P("Ankle", side), pre + "UpperLeg")
    B(pre + "Foot", P("Ankle", side), P("Toes", side), pre + "LowerLeg")
    B(pre + "Toes", P("Toes", side), P("ToeTip", side), pre + "Foot")
bpy.ops.object.mode_set(mode='OBJECT')

# clean the mesh a little so the heat weights can flow (many separate suit pieces)
bpy.context.view_layer.objects.active = body
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=0.0001 * H)
bpy.ops.object.mode_set(mode='OBJECT')

# automatic weights. The suit is many separate pieces, so the heat cannot flow through it: make a SOLID copy
# (voxel remesh: one closed skin), weigh that, then copy the weights onto the real suit (nearest surface).
proxy = body.copy(); proxy.data = body.data.copy(); proxy.name = "WeightProxy"
bpy.context.scene.collection.objects.link(proxy)
rm = proxy.modifiers.new("Remesh", 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = 0.008 * H; rm.adaptivity = 0
bpy.ops.object.select_all(action='DESELECT'); proxy.select_set(True); bpy.context.view_layer.objects.active = proxy
bpy.ops.object.modifier_apply(modifier="Remesh")
print("RIG proxy verts", len(proxy.data.vertices))
bpy.ops.object.select_all(action='DESELECT'); proxy.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
pz = sum(1 for v in proxy.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
print("RIG proxy unweighted", pz, "of", len(proxy.data.vertices))
# copy the weights to the real suit
for n in [b.name for b in arm.bones]:
    if n not in body.vertex_groups: body.vertex_groups.new(name=n)
dt = body.modifiers.new("Weights", 'DATA_TRANSFER'); dt.object = proxy
dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}; dt.vert_mapping = 'POLYINTERP_NEAREST'
dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active = body
bpy.ops.object.modifier_apply(modifier="Weights")
bpy.data.objects.remove(proxy, do_unlink=True)
# the suit follows the skeleton
body.parent = rig
am = body.modifiers.new("Armature", 'ARMATURE'); am.object = rig

# any vertex the heat did not reach: give it to the nearest bone (pieces floating inside the suit)
bones = [(b.name, rig.matrix_world @ b.head_local, rig.matrix_world @ b.tail_local) for b in arm.bones]
groups = {g.name: g for g in body.vertex_groups}
for n, _, _ in bones:
    if n not in groups: groups[n] = body.vertex_groups.new(name=n)
def seg_d(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.length_squared))); return (a + ab * t - p).length
fixed = 0
for v in body.data.vertices:
    tot = sum(g.weight for g in v.groups)
    if tot < 1e-4:
        p = body.matrix_world @ v.co
        best = min(bones, key=lambda bb: seg_d(p, bb[1], bb[2]))[0]
        groups[best].add([v.index], 1.0, 'REPLACE'); fixed += 1
print("RIG unweighted verts fixed", fixed, "of", len(body.data.vertices))

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                         bake_anim=False, use_armature_deform_only=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='AUTO')
print("RIG wrote", dst)
