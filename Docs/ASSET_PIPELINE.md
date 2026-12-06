# Roblox Studio → Unity asset pipeline

The whole art direction depends on this working well, so test it on one building
**before** any art-dependent work (design doc risk R3).

## 1. What survives the export

| Roblox | Exported? | Notes |
|---|---|---|
| Parts, wedges, cylinders, spheres | Yes | FBX/OBJ have no Roblox primitives, they become meshes |
| CSG unions / negations (`Union`, `Intersect`) | Yes, as baked meshes | The union is already resolved, no live CSG in Unity |
| MeshParts | Yes | |
| Decals, SurfaceGui, ImageLabels | **No** | Re-author in Unity (or bake into texture) |
| `SurfaceAppearance` (PBR) | **No** | Export textures separately, rebuild a Unity material |
| Roblox materials (Plastic, Wood, Neon…) | **No** | Roblox material definitions are proprietary; use Unity materials |
| Textures / images in `rbxassetid://` | Only if you download them | Studio → right click → Save to file |
| Post-processing / lighting / atmosphere | **No** | Set up in Unity |
| Scripts, Humanoids, Tools | **No** | Irrelevant to Unity |

Treat Roblox as a **modelling tool**, not an exporter: geometry comes out, look
is rebuilt in Unity.

## 2. Recommended export path

1. In Studio, select only the geometry of one asset (not the whole map).
2. **File → Export Selection… → `.obj`** for a quick static mesh, or use a
   `.rbxm` → Blender importer plugin (`Roblox-to-Blender`, `rbx2blend`) when you
   need real FBX with separate objects.
3. Raw `.rbxm` / `.rbxmx` / export dumps stay out of git (`/RawExports/`, see
   `.gitignore`). Only committed output goes into `Assets/_Project/Art/`.
4. If the mesh is very blocky, bevel the edges in Blender — a 2-3 mm bevel is
   what makes a Roblox part read as "real" under Unity lighting.

## 3. Scale — the one thing that breaks everything

Roblox studs are not metres. Do not eyeball it per asset; use one factor and
stick to it.

- Roblox door ≈ 7 studs tall, a real interior door ≈ 2.05 m.
- So export at **1 stud ≈ 0.29 m**, or simply scale the whole import in Unity's
  model importer so a standard door measures 2.05 m.
- Set the export/import **Scale Factor** once per folder + reuse an
  `AssetPostprocessor` (later, in code) so nothing drifts.
- Grey-box the world in metres so a section's `floorArea` is real m².

## 4. Pivot, rotation, units

- Roblox is Y-up like Unity, so rotations normally arrive upright.
- Origin: Roblox parts have their pivot at the part centre. For props, re-set the
  pivot in Blender so the base sits at `y = 0` — otherwise every placement
  needs an offset.
- Prefabs should be **1 unit = 1 metre**, forward = `+Z`.
- Houses are modular: export walls, doors, windows, roof pieces separately so
  the blueprint builder can assemble them instead of shipping whole buildings.

## 5. Materials and lighting

- One PBR material per surface family (plaster, wood, tile, metal, glass) —
  Roblox exports per-part colours, which is not a material.
- Use **Material Variants** (URP later) so all walls share one shader.
- Baked ambient occlusion in a texture is worth more than real-time AO on
  a 40-room hotel.
- Glass, water and the pool need Unity-specific setup; expect to redo them.

## 6. Performance budget

Keep Tier 3 (hotel, ~40 rooms) under ~120k triangles of props:

- props: 150-1500 tris each, no subdivision;
- reuse meshes aggressively (one chair mesh for 40 chairs);
- LOD groups for anything over ~500 tris;
- static-batch walls, floors and roofs — they never move;
- GPU-instance repeated furniture.

Roblox exports are already low-poly, so the budget is generous — the risk is
having *hundreds* of unique props, not big ones.

## 7. Naming + folders

```
Assets/_Project/Art/
  Architecture/   walls, floors, roofs, stairs, doors, windows
  Furniture/      beds, chairs, tables, kitchen, bathroom
  Tools/          axe, saw, chainsaw, excavator...
  Nature/         trees, bushes, weeds, rocks, flowers
  Restaurant/     kitchen line, machines, crates
  Materials/      shared materials + textures per surface family
```

Prefix with the source so re-imports are obvious: `rbx_wall_plaster_a.fbx`.
Keep the `.blend` next to the `.fbx` when one exists, so a fix is possible
without re-exporting from Studio.
