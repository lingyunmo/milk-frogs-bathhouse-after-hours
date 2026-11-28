using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    // One rig and finish palette for both the held articles and their scene counterparts.
    internal sealed class NightFieldGear : MonoBehaviour
    {
        const string Meshes = "Interface/PreviewMeshes/";
        readonly Dictionary<string, Material> finishes = new();

        internal static Transform CreateCase(Transform parent)
        {
            var body = new GameObject("封存交运匣").transform;
            body.SetParent(parent, false);
            var gear = body.gameObject.AddComponent<NightFieldGear>();
            gear.Piece(body, "FieldTools", "Core");
            return body;
        }

        internal Transform Piece(Transform parent, string file, string part = null)
        {
            var template = Resources.Load<GameObject>(Meshes + file);
            var root = new GameObject(part ?? file).transform;
            root.SetParent(parent, false);
            var raw = new GameObject("Imported axes").transform;
            raw.SetParent(root, false);
            var all = template.GetComponentsInChildren<Transform>(true);
            Vector3 Axis(string name) => template.transform.InverseTransformPoint(
                System.Array.Find(all, t => t.name == name).position);
            var forward = Axis("FieldForward");
            var rotation = Quaternion.Inverse(Quaternion.LookRotation(forward, Axis("FieldDorsal")));
            raw.localRotation = rotation;
            raw.localScale = Vector3.one * (.1f / forward.magnitude);
            if ((rotation * Axis("FieldRight")).x < 0f) root.localScale = new Vector3(-1f, 1f, 1f);

            foreach (var src in template.GetComponentsInChildren<Renderer>(true))
            {
                if (part != null && src.name != part) continue;
                // The exported meshes use a shared wrist origin, including the handle and sleeve.
                var node = Instantiate(src.gameObject,raw,false);
                var local = template.transform.worldToLocalMatrix * src.transform.localToWorldMatrix;
                node.transform.SetLocalPositionAndRotation(local.GetColumn(3),local.rotation);
                node.transform.localScale = local.lossyScale;
                var renderer = node.GetComponent<Renderer>();
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = Finish(mats[i] ? mats[i].name : "Steel");
                renderer.sharedMaterials = mats;
            }
            return root;
        }

        internal Material Graphite => Finish("Rubber");

        Material Finish(string name)
        {
            if (finishes.TryGetValue(name, out var known)) return known;
            var material = new Material(Shader.Find("Standard")) { name = name, hideFlags = HideFlags.DontSave };
            finishes.Add(name,material);
            var (color, metal, gloss) = name switch
            {
                "Glove" => (new Color(.98f,.95f,.89f), .015f,.26f),
                "Docket" => (new Color(.98f,.96f,.89f),0f,.17f),
                "Sleeve" => (new Color(.84f,.90f,.84f),0f,.20f),
                "Cuff" => (new Color(.62f,.58f,.46f),0f,.21f),
                "Brass" => (new Color(.76f,.54f,.27f),.55f,.49f),
                "Enamel" => (new Color(.36f,.52f,.40f),.28f,.37f),
                "Glow" => (new Color(.44f,.82f,.68f),.22f,.59f),
                "Rubber" => (new Color(.15f,.14f,.12f),.03f,.29f),
                "Green" => (new Color(.24f,.42f,.26f),.12f,.34f),
                "Ochre" => (new Color(.78f,.56f,.21f),.08f,.28f),
                "Paper" => (new Color(.84f,.78f,.65f),.015f,.18f),
                _ => (new Color(.57f,.59f,.57f),.51f,.43f)
            };
            material.color = color;
            material.SetFloat("_Metallic",metal);
            material.SetFloat("_Glossiness",gloss);
            bool fabric = name is "Glove" or "Cuff" or "Sleeve";
            if (fabric || name is "Enamel" or "Steel")
            {
                string surface = fabric ? "Finishes/Linen" : "Finishes/Service/Steel";
                material.mainTexture = fabric ? Resources.Load<Texture2D>(Meshes+(name=="Glove" ? "FieldGloveCloth" : "FieldSleeveWeave")) :
                    Resources.Load<Texture2D>(surface+"Color");
                material.SetTexture("_BumpMap",Resources.Load<Texture2D>(surface+"Normal"));
                material.SetFloat("_BumpScale", fabric ? .32f : .25f);
                material.mainTextureScale = Vector2.one * (name=="Glove" ? 1f : 1.2f);
                material.EnableKeyword("_NORMALMAP");
            }
            if (name == "Docket") material.mainTexture=Resources.Load<Texture2D>(Meshes+"FaultPaper");
            // The hands render in the overlay after the world's indirect pass. Supply a dim
            // reflected component that keeps the weave and worn edges legible in backlight.
            if (fabric || name=="Docket")
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap",material.mainTexture);
                material.SetColor("_EmissionColor", name=="Sleeve" ? new Color(.052f,.053f,.044f) :
                    name=="Cuff" ? new Color(.083f,.073f,.052f) :
                    name=="Docket" ? new Color(.12f,.11f,.09f) : new Color(.15f,.13f,.10f));
            }
            if (name == "Glow")
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",new Color(.10f,.57f,.43f));
            }
            return material;
        }

        internal Transform Supply(Transform parent, NightItemId item)
        {
            string path = item switch
            {
                NightItemId.Torch => "Props/small_plastic_torch/Model",
                NightItemId.Counterweight => "Props/metal_toolbox/Model",
                NightItemId.Stone => Meshes+"Stone",
                NightItemId.Battery => Meshes+"Cell",
                NightItemId.Starter => Meshes+"Starter",
                NightItemId.Seal => Meshes+"Seal",
                _ => Meshes+"Receipt"
            };
            var root = new GameObject(item.ToString()).transform;
            root.SetParent(parent,false);
            var model = Instantiate(Resources.Load<GameObject>(path), root, false);
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = new Bounds();
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                var b = renderer.localBounds;
                for (int k = 0; k < 8; k++)
                {
                    var sign = new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1);
                    var point = root.InverseTransformPoint(renderer.transform.TransformPoint(b.center+Vector3.Scale(b.extents,sign)));
                    if (i==0 && k==0) bounds=new Bounds(point,Vector3.zero); else bounds.Encapsulate(point);
                }
                var slots = renderer.sharedMaterials;
                for (int j = 0; j < slots.Length; j++)
                    slots[j] = SupplyFinish(item, slots[j] ? slots[j].name : "");
                renderer.sharedMaterials = slots;
            }
            var size=bounds.size;
            float length = item switch
            {
                NightItemId.Counterweight => .255f, NightItemId.Torch => .178f,
                NightItemId.Battery => .058f, NightItemId.Stone => .047f,
                NightItemId.Starter => .090f, NightItemId.Seal => .076f, _ => .192f
            };
            float scale=length/Mathf.Max(.001f,size.x,size.y,size.z);
            model.transform.localScale *= scale;
            model.transform.localPosition = (model.transform.localPosition-bounds.center)*scale;
            // Inventory paperwork is authored upright. Lay its printed face toward the player's eyes.
            if (path.EndsWith("Receipt") && size.y < size.x && size.y < size.z)
                root.localRotation = Quaternion.Euler(24,0,0);
            return root;
        }

        Material SupplyFinish(NightItemId item, string slot)
        {
            if (item == NightItemId.Starter || item == NightItemId.Seal || item == NightItemId.Stone)
                return Finish(item == NightItemId.Seal ? "Rubber" : "Steel");
            string key=item+"/"+slot;
            if (finishes.TryGetValue(key,out var existing)) return existing;
            var material=new Material(Finish("Paper")) { name = key };
            finishes.Add(key,material);
            if (item is NightItemId.Torch or NightItemId.Counterweight)
            {
                string folder=item==NightItemId.Torch?"small_plastic_torch":"metal_toolbox";
                string path="Props/"+folder+"/"+folder;
                material.color=Color.white;
                material.mainTexture=Resources.Load<Texture2D>(path+"_diff_2k");
                material.SetTexture("_BumpMap",Resources.Load<Texture2D>(path+"_nor_gl_2k"));
                material.SetFloat("_Glossiness",.36f);
                material.EnableKeyword("_NORMALMAP");
            }
            else if (item==NightItemId.Battery)
            {
                material.mainTexture=Resources.Load<Texture2D>(Meshes+"CellWrap");
                material.SetFloat("_Glossiness",.43f);
            }
            else if (item is NightItemId.LostPair or NightItemId.Print)
                material.mainTexture=Resources.Load<Texture2D>("Interface/Items/"+(item==NightItemId.LostPair ? "LostPair" : "FloodWatch"));
            else
                material.mainTexture=Resources.Load<Texture2D>(Meshes+"FaultPaper");
            return material;
        }

        void OnDestroy()
        {
            foreach (var material in finishes.Values) if (material) Destroy(material);
        }
    }
}
