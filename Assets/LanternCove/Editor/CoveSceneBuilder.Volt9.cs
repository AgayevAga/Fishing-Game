using System.Collections.Generic;
using LanternCove;
using UnityEditor;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// The blue boat's things on Thunder Isle (ArtSource/volt9.py makes them, volt9_plan.py checks where they stand).
    /// What never moves is melted together like the town; everything the story touches hangs under VoltStage instead.
    public static partial class CoveSceneBuilder
    {
        static void VoltNine(Isle s, Transform things, Transform folk, List<Light> lanterns)
        {
            var w = VoltPlan.Solid;
            w["Volt9Shed"] = "b 0 0.1 0.05 3.9 0.37 2.8 0;b 0 1.3 -1.17 3.75 2.4 0.2 0;b -1.82 1.3 0 0.2 2.3 2.4 0;b 1.82 1.3 0 0.2 2.3 2.4 0;b -0.1 0.85 -0.78 3 1.2 0.6 0;b 1.05 0.5 0.35 0.5 0.6 0.5 0;b -2.75 0.3 0.1 1.6 0.62 1.4 0";
            w["Volt9Table"] = "d 1 0 0.68;b 0 0.2 1.36 0.42 0.44 0.42 0;b 1.18 0.2 0.68 0.42 0.44 0.42 0;b 1.18 0.2 -0.68 0.42 0.44 0.42 0;b 0 0.2 -1.36 0.42 0.44 0.42 0;b -1.18 0.2 -0.68 0.42 0.44 0.42 0";
            w["Volt9Trivet"] = "d 0.75 -0.1 0.42"; w["Volt9Lamp"] = "c 0.16 3.2"; w["Volt9Winch"] = "b 0 0.65 0.08 1.1 1.3 1.1 0";
            w["Volt9PoleA"] = "b -0.6 -2 0.2 4.6 5.6 4 0"; w["Volt9PoleB"] = "b 0.6 -2 -0.2 4.6 5.6 4 0"; w["Volt9Rock"] = "d 8 -6 1.2;b -1 2 0 7 1.2 4.4 0;b 4.3 2.5 -0.2 4 3 5 0";

            float turn = s.Yaw + VoltPlaces9.BridgeTurn; Vector3 At(Vector2 l, float h) { var p = s.World(l); return new Vector3(p.x, h, p.y); }
            Vector3 On(Vector2 l) { var p = s.World(l); return new Vector3(p.x, Island.Height(p.x, p.y), p.y); }

            // the ones that stay put
            var still = new GameObject("Volt9Things").transform; still.SetParent(things, false); still.position = s.Centre3; still.gameObject.AddComponent<StaticMerge>(); var solid = new GameObject("Volt9Solids").transform; solid.SetParent(things, false); solid.position = s.Centre3;
            var shed = VoltModel("Volt9Shed", still, On(VoltPlaces9.Shed), s.Yaw + 122f, 1f, false); VoltSolid("Volt9Shed", solid, shed.transform); lanterns.Add(VoltLight(solid, shed.transform.TransformPoint(new Vector3(0.95f, 2.1f, 1.35f)), 7f)); Claim(s.World(VoltPlaces9.Shed), 3.4f);
            var table = VoltModel("Volt9Table", still, On(VoltPlaces9.Table), s.Yaw + 20f, 1f, false); VoltSolid("Volt9Table", solid, table.transform); Claim(s.World(VoltPlaces9.Table), 2f);
            var fire = VoltModel("Volt9Trivet", still, On(VoltPlaces9.Fire) - Vector3.up * 0.02f, s.Yaw + 200f, 1f, false); VoltSolid("Volt9Trivet", solid, fire.transform); Claim(s.World(VoltPlaces9.Fire), 1.2f);

            // the ones the story moves, lights or hides
            var stage = new GameObject("VoltStage").AddComponent<VoltStage>(); var root = stage.transform; root.SetParent(things.parent, false);
            Transform Holder(string name, Vector3 at, float yaw, Transform under = null) { var t = new GameObject(name).transform; t.SetParent(under != null ? under : root, false); t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); return t; }
            Transform Inside(string model, string name, Transform under, Vector3 at, float yaw = 0f) { var g = VoltModel(model, under, Vector3.zero, 0f, 1f, false); g.name = name; g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); return g.transform; }

            var lamp = VoltModel("Volt9Lamp", root, VoltPlaces9.OnBridge(1.86f, 0f, 1.5f), turn + 90f, 1f, false); lamp.name = "NellLamp"; stage.NellLamp = lamp.transform; VoltSolid("Volt9Lamp", lamp.transform, lamp.transform);
            var light = VoltLight(lamp.transform, lamp.transform.TransformPoint(new Vector3(-0.62f, 2.2f, -0.35f)), 9f); light.name = "NellLight";
            var winch = VoltModel("Volt9Winch", root, VoltPlaces9.OnBridge(1f, 0f, -2.9f), turn + 90f, 1f, false); winch.name = "Winch"; stage.Winch = winch.transform; VoltSolid("Volt9Winch", winch.transform, winch.transform); Inside("Volt9Crank", "Handle", winch.transform, new Vector3(0.5f, 0.85f, 0f));

            stage.poles = new Transform[2]; for (int i = 0; i < 2; i++) { var p = VoltModel(i == 0 ? "Volt9PoleA" : "Volt9PoleB", root, At(i == 0 ? VoltPlaces9.Pole1 : VoltPlaces9.Pole2, 0f), s.Yaw + (i == 0 ? 205f : 170f), 1f, false); p.name = "Pole" + (i + 1); stage.poles[i] = p.transform; VoltSolid(i == 0 ? "Volt9PoleA" : "Volt9PoleB", root, p.transform); }

            var kite = Holder("Kite", root.position, 0f); stage.Kite = kite; var hang = Holder("Sway", kite.position, 0f, kite); var kiteBody = VoltModel("Volt9Kite", hang, kite.position, 0f, 1.15f, true); kiteBody.name = "Body";
            stage.Kettle = Inside("Volt9Kettle", "Kettle", root, Vector3.zero); stage.Kettle.SetPositionAndRotation(fire.transform.TransformPoint(new Vector3(0f, 0.458f, 0f)), Quaternion.Euler(0f, s.Yaw + 250f, 0f)); Inside("Volt9Lid", "Lid", stage.Kettle, new Vector3(0f, 0.385f, 0f));
            stage.Fork = Inside("Volt9Fork", "Fork", root, Vector3.zero); stage.Fork.gameObject.SetActive(false);
            stage.Plank = Holder("Plank", s.Centre3, 0f); Inside("Volt9Plank", "Body", stage.Plank, Vector3.zero);
            var plates = new List<GameObject>(); for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; var p = Inside(i == 5 ? "Volt9Plate" : "Volt9PlateA", i == 5 ? "NellPlate" : "Plate" + i, root, Vector3.zero); p.SetPositionAndRotation(table.transform.TransformPoint(new Vector3(Mathf.Sin(a) * 0.68f, 0.686f, Mathf.Cos(a) * 0.68f)), table.transform.rotation * Quaternion.Euler(0f, i * 60f + 180f, 0f)); plates.Add(p.gameObject); } stage.plates = plates.ToArray();

            // far out: the rock with her hut, her lamp and somebody tiny, half as big again so that you can see her at all
            var rock = VoltModel("Volt9Rock", root, At(VoltPlaces9.FarRock, 0f), s.Yaw + 335f, 1f, false); rock.name = "Rock"; stage.Rock = rock.transform; VoltSolid("Volt9Rock", rock.transform, rock.transform); Inside("Volt9RockLamp", "Lamp", rock.transform, Vector3.zero);
            stage.farNell = Inside("Volt9Far", "FarNell", rock.transform, new Vector3(-0.7f, 2.6f, 1.75f)); stage.farNell.localScale = Vector3.one * 1.7f; stage.farArm = Inside("Volt9FarArm", "Arm", stage.farNell, new Vector3(0.2f, 0.86f, 0f)); stage.farNell.gameObject.SetActive(false);

            // the storm
            var storm = Holder("Storm", At(VoltPlaces9.FarRock, 34f), 0f); stage.stormHome = At(VoltPlaces9.FarRock, 0f); stage.stormMat = Mat("VoltStorm", "LanternCove/VoltStorm"); stage.airMat = Mat("VoltAir", "LanternCove/VoltAir"); stage.wireMat = mVertex; stage.inkMat = mOutline; stage.storm = new Transform[3];
            for (int i = 0; i < 3; i++) { var g = new GameObject("Storm" + "ABC"[i]); g.transform.SetParent(storm, false); g.AddComponent<MeshFilter>().sharedMesh = ModelMeshes("VoltStorm" + "ABC"[i])[0]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = stage.stormMat; r.receiveShadows = false; NoShadow(g); stage.storm[i] = g.transform; }

            // the blue boat, with the real Nell in it
            stage.Blue = Holder("Blue", s.Berth, s.BerthYaw); var boat = Inside("Volt9Boat", "Body", stage.Blue, Vector3.zero); var rower = Holder("Rower", Vector3.zero, 0f, boat); rower.localPosition = new Vector3(0f, -0.03f, -0.5f); rower.localRotation = Quaternion.identity; rower.localScale = Vector3.one * 1.12f; stage.rower = rower;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "Folk/Nell.fbx"); if (fbx == null) throw new System.Exception("Villager missing: Nell (run ArtSource/nell.py)"); var skin = FolkSkin("Nell");
            foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>())
            {
                string n = mf.sharedMesh.name; n = n.Substring(n.IndexOf('_') + 1); if (n == "Blink") continue;
                var part = new GameObject(n).transform; part.SetParent(rower, false); part.localPosition = fbx.transform.InverseTransformPoint(mf.transform.position); part.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { skin, mOutline };
                if (n is "LegL" or "LegR") part.localRotation = Quaternion.Euler(-84f, 0f, 0f); else if (n == "ArmL") part.localRotation = Quaternion.Euler(-40f, 0f, 0f);
                else if (n == "ArmR") { part.localRotation = Quaternion.Euler(-136f, 0f, 0f); stage.rowerArm = part; var oar = Model("Oar", "Oar", part, new Vector3(0.1f, -0.49f, -0.02f), 0f, 0.85f).transform; oar.localRotation = Quaternion.Euler(35f, 0f, 0f); }
            }

            // Nell at the harbour, beside Rook. She is asleep (switched off) until the story has brought her home
            stage.nell = Folk(folk, "Nell", s.World(new Vector2(7.4f, -70.2f)), s.Yaw + 200f, 1.15f, Villager.Habit.Stand); stage.nell.gameObject.SetActive(false);

            // his boat in blue: the same four hulls, painted, with everybody's planks on her side
            var mine = Object.FindFirstObjectByType<Boat>(FindObjectsInactive.Include); if (mine == null) throw new System.Exception("Volt9: no Boat in the scene yet"); string[] hull = { "BoatTern", "BoatSeaTern", "BoatIceTern", "BoatStormTern" }; mine.blues = new GameObject[4];
            for (int i = 0; i < 4; i++) { mine.blues[i] = Model(hull[i] + "Blue", hull[i] + "Blue", mine.transform, Vector3.zero); mine.blues[i].SetActive(false); }
        }
    }
}
