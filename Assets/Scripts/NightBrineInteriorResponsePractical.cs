using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    // Only one shaded pool is needed for these separated rooms. The actual lenses remain in the world.
    internal sealed class NightBrineInteriorResponsePractical : MonoBehaviour
    {
        NightWorld world;
        Light pool;
        internal void Setup(NightWorld owner, Texture cookie)
        {
            world = owner;
            pool = new GameObject("室内工作灯的近景光池").AddComponent<Light>();
            pool.transform.SetParent(transform, false);
            pool.type = LightType.Spot;
            pool.range = 4.8f;
            pool.spotAngle = 76;
            pool.innerSpotAngle = 40;
            pool.renderMode = LightRenderMode.ForcePixel;
            pool.shadows = LightShadows.Hard;
            pool.shadowCustomResolution = 256;
            pool.shadowNearPlane = .08f;
            pool.shadowBias = .035f;
            pool.shadowNormalBias = .24f;
            pool.color = new Color(1f,.81f,.57f);
            pool.cookie = cookie;
            pool.intensity = 0;
            pool.enabled = false;
        }

        void LateUpdate()
        {
            if (pool) world.LightIndoorWorktop(pool);
        }

        void OnDestroy() => world?.DisposeIndoorFinishes();
    }

    internal sealed partial class NightWorld
    {
        Material indoorLens, indoorEnamel, indoorBand;
        MaterialPropertyBlock lensProperties;
        RoomShock nearbyLamp;
        Vector3 lastLampEar;
        float nextLampSearch;
        static readonly int IndoorGlow = Shader.PropertyToID("_EmissionColor");

        void PrepareIndoorFinishes()
        {
            var std = Shader.Find("Standard");
            indoorEnamel = new Material(std) { name = "职工茶缸 · 象牙白搪瓷", color = new Color(.85f,.81f,.70f) };
            indoorEnamel.SetFloat("_Glossiness",.71f);
            indoorEnamel.SetFloat("_Metallic",.09f);
            var normal = Resources.Load<Texture2D>("Finishes/Night/CeramicNormal");
            if (normal)
            {
                indoorEnamel.SetTexture("_BumpMap",normal);
                indoorEnamel.SetTextureScale("_BumpMap",new Vector2(2,1));
                indoorEnamel.SetFloat("_BumpScale",.065f);
                indoorEnamel.EnableKeyword("_NORMALMAP");
            }
            indoorBand = new Material(std) { name = "杯沿钴蓝釉", color = new Color(.064f,.19f,.26f) };
            indoorBand.SetFloat("_Glossiness",.68f);
            indoorLens = new Material(std) { name = "棱纹灯罩与钨丝", color = new Color(.55f,.40f,.20f) };
            indoorLens.SetFloat("_Glossiness",.72f);
            indoorLens.EnableKeyword("_EMISSION");
            indoorLens.SetColor(IndoorGlow, new Color(2.95f,1.58f,.60f));
            lensProperties = new MaterialPropertyBlock();
        }

        internal void DisposeIndoorFinishes()
        {
            if (indoorLens) Object.Destroy(indoorLens);
            if (indoorEnamel) Object.Destroy(indoorEnamel);
            if (indoorBand) Object.Destroy(indoorBand);
        }

        void DressIndoorLens(RoomShock room, DetailMesh frame)
        {
            Vector3 mount = room.fitting.position;
            Vector3 p = room.hanging == HangingItem.CagedLamp
                ? mount + new Vector3(.038f,-.517f,.024f)
                : mount + new Vector3(.17f,-.247f,.05f);
            float radius = room.hanging == HangingItem.CagedLamp ? .058f : .039f;
            if (room.hanging != HangingItem.CagedLamp)
            {
                frame.Pipe(mount + Vector3.right * .08f, p + Vector3.up * .082f,.011f,10);
                frame.Pipe(p + Vector3.up * .09f, p + Vector3.up * .011f,.025f,14);
            }
            frame.Pipe(p + Vector3.up * .038f,p,radius * 1.07f,24);
            room.lampFoot = IndoorNode(room.fitting, "工作灯出光口", p);
            var points = new List<Vector3> { Vector3.down * .017f };
            var uv = new List<Vector2> { new(.5f,.5f) };
            var tris = new List<int>();
            const int segments = 32;
            // The lens flares downwards. Its sides stay visible at a player's shallow viewing angle.
            for (int j = 0; j < segments; j++)
            {
                float a = 2 * Mathf.PI * j / segments;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                points.Add(new(x * radius * .64f, -.016f, z * radius * .64f));
                points.Add(new(x * radius, .001f, z * radius));
                uv.Add(new(.5f + .33f*x,.5f + .33f*z));
                uv.Add(new(.5f + .5f*x,.5f + .5f*z));
                int i = 1 + j * 2, next = 1 + ((j + 1) % segments) * 2;
                tris.Add(0); tris.Add(i); tris.Add(next);
                tris.Add(i); tris.Add(i+1); tris.Add(next+1);
                tris.Add(i); tris.Add(next+1); tris.Add(next);
            }
            PlaceIndoorMesh(room.lampFoot,"压花罩玻璃",points,uv,tris,indoorLens);
            room.lens = room.lampFoot.GetComponent<Renderer>();
            room.lens.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = -1; i <= 1; i++)
            {
                float x = i * radius * .52f;
                float z = Mathf.Sqrt(radius * radius - x * x);
                frame.Pipe(p + new Vector3(x,-.0185f,-z),p + new Vector3(x,-.0185f,z),.0021f,6);
            }
        }

        void SetIndoorLens(RoomShock room, float level)
        {
            if (Mathf.Abs(room.bulbLevel - level) < .002f) return;
            room.bulbLevel = level;
            lensProperties.SetColor(IndoorGlow,new Color(2.95f,1.58f,.60f) * level);
            room.lens.SetPropertyBlock(lensProperties);
        }

        internal void LightIndoorWorktop(Light pool)
        {
            if (indoorWave == null || !game.Player || !game.Player.Eyes) { pool.enabled = false; return; }
            var eye = game.Player.Eyes.position;
            if (Time.unscaledTime >= nextLampSearch || (lastLampEar-eye).sqrMagnitude > 2.25f)
            {
                lastLampEar = eye;
                nextLampSearch = Time.unscaledTime + .16f;
                float best = 7.0f * 7.0f;
                nearbyLamp = null;
                foreach (var room in indoorWave)
                {
                    if (eye.y < room.floor || eye.y > room.mountingY + .08f) continue;
                    var lamp = room.lampFoot.position;
                    float distance = (eye-lamp).sqrMagnitude;
                    if (distance >= best) continue;
                    if (Physics.Linecast(eye,lamp + Vector3.down * .09f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    nearbyLamp = room;
                    best = distance;
                }
            }
            if (nearbyLamp == null) { pool.enabled = false; return; }
            var lit = nearbyLamp;
            Vector3 lampOrigin = lit.lampFoot.position;
            // Aim between the shelf lip and the landing place so a falling object stays in the light.
            Vector3 desk = lit.ledge + lit.outward * .29f;
            desk.y -= .17f;
            Vector3 aimed = (desk - lampOrigin).normalized;
            aimed = lit.fitting.rotation * aimed;
            pool.transform.SetPositionAndRotation(lampOrigin + aimed * .07f, Quaternion.LookRotation(aimed,lit.outward));
            pool.intensity = 6.4f * lit.bulbLevel;
            pool.enabled = true;
        }
    }
}
