# Akari Tripo ledger

**195 spent / 605 remaining, estimated.** The project started with 800 credits. The user confirmed 770 left after the open fan and Hellwheel pilot. Tripo Studio MCP reports task state without billing data. The remaining eleven generations are estimated at 15 credits each, matching the pilot. That leaves the 200-credit polish reserve and 405 additional credits unused.

| Phase | Models | Estimated spend | Cap |
|---|---:|---:|---:|
| Shaders | 0 | 0 | 0 |
| Fans | 2 | 30 | 120 |
| Mask and halo | 2 | 30 | 160 |
| Attack effects | 9 | 135 | 300 |

All 13 models used HD v3.1 Standard triangles with textures off. Both fans and the mask used isolated references from Akari’s existing artwork. The body remains the painted PSB. No retries, AI texturing, paid retopology or upscaling were used. Own-model exports are counted at zero subject to plan limits. Blender reduced the 480-triangle petal export to 156 triangles locally.

The Unity assets and binary STL sources are under `Assets/Kage/Art/Tripo/Akari`. Use **Kage → Akari → Rebuild Tripo meshes** to rebuild the meshes and materials without calling Tripo. The editor builder maintains the references on `Resources/AkariAttackEffects.asset`. The eight compiled Effekseer cues supply short impact accents. The Unity mesh renderers and particle systems supply the moving forms.

## Call history

| Asset | MCP operation | State | Generation task | Estimated spent / remaining |
|---|---|---|---|---|
| Phase 0 shaders | Local | Done | | 0 / 800 |
| Open fan | create_image_upload_grant | ok |  | 0 / 800 |
| Open fan | image_to_model | submit | 01a292f7-b79d-72e8-a48f-1f2f52bd29d2 | 15 / 785 |
| fan | get_model_task | submit |  | 15 / 785 |
| fan | get_model_task | success |  | 15 / 785 |
| fan | export_model | submit |  | 15 / 785 |
| fanExport | get_model_task | submit |  | 15 / 785 |
| fanExport | get_model_task | success |  | 15 / 785 |
| fan | get_model_export | ok |  | 15 / 785 |
| Hellwheel | text_to_model | submit | 01a292f8-a38e-7165-bf5b-759d0e2b2c9f | 30 / 770 |
| wheel | get_model_task | submit |  | 30 / 770 |
| wheel | get_model_task | submit |  | 30 / 770 |
| wheel | get_model_task | submit |  | 30 / 770 |
| wheel | get_model_task | success |  | 30 / 770 |
| wheel | export_model | submit |  | 30 / 770 |
| wheelExport | get_model_task | success |  | 30 / 770 |
| wheel | get_model_export | ok |  | 30 / 770 |
| Pilot balance | User confirmed | verified | | 30 / 770 |
| Halo | text_to_model | submit | 01a2930b-5d87-7abf-978e-8698f3ed41b3 | 45 / 755 |
| Halo | get_model_task | success |  | 45 / 755 |
| Halo | export_model | submit |  | 45 / 755 |
| HaloExport | get_model_task | success |  | 45 / 755 |
| Halo | get_model_export | ok |  | 45 / 755 |
| Closed | create_image_upload_grant | ok |  | 45 / 755 |
| Closed | image_to_model | submit | 01a2930c-5fac-7090-b55e-c523937ac27a | 60 / 740 |
| Closed | get_model_task | success |  | 60 / 740 |
| Closed | export_model | submit |  | 60 / 740 |
| ClosedExport | get_model_task | success |  | 60 / 740 |
| Closed | get_model_export | ok |  | 60 / 740 |
| Mask | create_image_upload_grant | ok |  | 60 / 740 |
| Mask | image_to_model | submit | 01a2930f-7ace-7d89-bab4-121b25545b87 | 75 / 725 |
| Mask | get_model_task | submit |  | 75 / 725 |
| Mask | get_model_task | success |  | 75 / 725 |
| Mask | export_model | submit |  | 75 / 725 |
| MaskExport | get_model_task | success |  | 75 / 725 |
| Mask | get_model_export | ok |  | 75 / 725 |
| OniFangs | text_to_model | submit | 01a29310-7fcd-7b31-9825-ed9bf7b3d2cd | 90 / 710 |
| OniFangs | get_model_task | submit |  | 90 / 710 |
| OniFangs | get_model_task | success |  | 90 / 710 |
| OniFangs | export_model | submit |  | 90 / 710 |
| OniFangsExport | get_model_task | success |  | 90 / 710 |
| OniFangs | get_model_export | ok |  | 90 / 710 |
| BloodSun | text_to_model | submit | 01a29311-8872-7880-a9d6-cba1f8df7b94 | 105 / 695 |
| BloodSun | get_model_task | success |  | 105 / 695 |
| BloodSun | export_model | submit |  | 105 / 695 |
| BloodSunExport | get_model_task | success |  | 105 / 695 |
| BloodSun | get_model_export | ok |  | 105 / 695 |
| LotusBloom | text_to_model | submit | 01a29312-4c20-7534-9d25-19804dd468af | 120 / 680 |
| LotusBloom | get_model_task | submit |  | 120 / 680 |
| LotusBloom | get_model_task | success |  | 120 / 680 |
| LotusBloom | export_model | submit |  | 120 / 680 |
| LotusBloomExport | get_model_task | success |  | 120 / 680 |
| LotusBloom | get_model_export | ok |  | 120 / 680 |
| TornadoFunnel | text_to_model | submit | 01a29313-5220-7d75-97ca-b527ac4afd7e | 135 / 665 |
| TornadoFunnel | get_model_task | submit |  | 135 / 665 |
| TornadoFunnel | get_model_task | success |  | 135 / 665 |
| TornadoFunnel | export_model | submit |  | 135 / 665 |
| TornadoFunnelExport | get_model_task | success |  | 135 / 665 |
| TornadoFunnel | get_model_export | ok |  | 135 / 665 |
| SlashArc | text_to_model | submit | 01a29314-54e2-71b2-850d-37e173b4fbaa | 150 / 650 |
| SlashArc | get_model_task | success |  | 150 / 650 |
| SlashArc | export_model | submit |  | 150 / 650 |
| SlashArcExport | get_model_task | success |  | 150 / 650 |
| SlashArc | get_model_export | ok |  | 150 / 650 |
| SpikePillar | text_to_model | submit | 01a29315-1bd6-7626-b4b1-ca4eeda706f9 | 165 / 635 |
| SpikePillar | get_model_task | success |  | 165 / 635 |
| SpikePillar | export_model | submit |  | 165 / 635 |
| SpikePillarExport | get_model_task | success |  | 165 / 635 |
| SpikePillar | get_model_export | ok |  | 165 / 635 |
| FanDart | text_to_model | submit | 01a29315-d8de-77e0-814a-7dcf22cf846b | 180 / 620 |
| FanDart | get_model_task | success |  | 180 / 620 |
| FanDart | export_model | submit |  | 180 / 620 |
| FanDartExport | get_model_task | success |  | 180 / 620 |
| FanDart | get_model_export | ok |  | 180 / 620 |
| PetalShard | text_to_model | submit | 01a29316-a431-796c-9fb2-bcb2481a6aaf | 195 / 605 |
| PetalShard | get_model_task | submit |  | 195 / 605 |
| PetalShard | get_model_task | submit |  | 195 / 605 |
| PetalShard | get_model_task | success |  | 195 / 605 |
| PetalShard | export_model | submit |  | 195 / 605 |
| PetalShardExport | get_model_task | success |  | 195 / 605 |
| PetalShard | get_model_export | ok |  | 195 / 605 |
