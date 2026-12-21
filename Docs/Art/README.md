# Original art direction and model production
Kingdom_Art_Direction.png and Wolf_Progression_Concept.png are original reference images, not in-engine captures.
Model_Review_Wolf.png, Model_Review_City.png and Model_Review_Troops.png are actual offline Blender renders of the authored assets, not Unity or Android screenshots. Model_Review_Realm.png is an actual offline render of the two new imported low-poly realm landmarks. Model_Review_BattleLayout.png shows the actual imported troop meshes, linked model instances, opposing faction banners and representative formation spacing under an offline review camera; it is not a game screenshot.

## Authored assets
- Six separate articulated Wolf hero meshes (0–5 stars), each with a reduced-detail city variant; named pivots and material groups support idle animation and the four mutually exclusive element effects.
- Eight city building meshes (Town Hall, Barracks, Farm, Lumber Mill, Forge, Academy, Hospital, Quarry), two pine models and a mossy rock.
- Runtime integration loads the original FBX assets, normalizes their orientation and bounds, and applies materials and animated visual effects. Existing procedural geometry remains a local fallback. Building level milestones add architectural details.
- Four original articulated combat units: badger shield infantry (4,038 triangles), wolf cavalry on a boar (3,508), fox archers (3,150), and wheeled ballista (2,684). Named leg, knee, weapon, mount and wheel pivots provide runtime articulation. Individual player/rival faction colors share source geometry. 
- Replay formation rendering shows up to 15 representative pieces per side across the four classes (5 infantry, 4 cavalry, 4 archers, 2 siege), not actual troop totals. Exact report counts remain independent. Actual imported troop copies were checked visually in Blender in the formation review. Runtime code has authored mesh normalization, movement/attack poses, directed projectiles, casualty fall animation, textured clearing and forest edges. The map also has class-specific marching miniatures and selected/active route dashes.
- Two original 2,200-triangle realm landmarks (city keep and territory outpost), with orientation anchors, shared faction platform colors and native map integration.
- All 29 FBX exports were independently reimported in Blender 4.3.2 and checked for geometry, materials and anchors. The validation report records triangulated mesh counts. These assets total 381,798 triangles across all 29 exported files, not an estimate of visible scene triangles.

The reproducible model scripts live in Tools/art. For Blender batch invocations, see their module headers. Asset manifests live beside the exports in Assets/Resources/Models; ArtImportChecks.cs validates imported runtime assets in Unity before build.

## Limitations
The stylized hand-authored assets are a first production-model pass, not yet equivalent to the visual quality of the art direction or a commercial strategy game. The Unity imports, camera, lighting, animation, shaders, touch layout and performance remain unverified in-engine. Rigging, texture work, additional character and environment variety, animation refinement and physical-device QA are still required.
