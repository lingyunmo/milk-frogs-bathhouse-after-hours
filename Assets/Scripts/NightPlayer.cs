using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightPlayer : MonoBehaviour
    {
        internal const int PlayerLayer = 8;
        internal const int ViewModelLayer = 9;
        const int SceneMask = ~(1 << PlayerLayer);
        const float WalkSpeed = 1.90f;
        const float RunSpeed = 3.55f;
        const float SprintDrainPerSecond = .218f / 10f;
        const float CrouchSpeed = 1.10f;
        const float StandingHeight = 1.70f;
        const float CrouchHeight = .54f;
        internal bool CarryingLoad, HaulTrained;
        float torchStrength = 2.64f;
        float beamAngle = 65;
        const float TorchWarmup = .15f;

        internal CharacterController Body { get; private set; }
        internal Transform Eyes { get; private set; }
        internal bool Crouched { get; private set; }
        internal bool Sprinting { get; private set; }
        internal bool Exhausted { get; private set; }
        internal float Stamina { get; private set; } = 1;
        internal bool TorchOn => torch.enabled;
        internal Light Beam => torch;
        internal bool Vaulting => vaultTime > 0;
        internal Vector3 Feet => transform.position;
        float pitch, vertical, footDistance, vaultTime, breathDelay, bobPhase, eyeHeight, torchWarmupProgress;
        Vector3 planarVelocity, vaultStart, vaultEnd, lastGround;
        Light torch;
        Camera handsCamera;
        Transform heldTorch;

        internal void SetUp(Camera camera)
        {
            gameObject.layer = PlayerLayer;
            Body = gameObject.AddComponent<CharacterController>();
            Body.radius = .25f;
            Body.skinWidth = .04f;
            Body.stepOffset = .31f;
            Body.minMoveDistance = 0;
            Eyes = camera.transform;
            Eyes.SetParent(transform, false);
            Eyes.localPosition = Vector3.up * 1.60f;
            Eyes.localRotation = Quaternion.identity;
            if (!camera.GetComponent<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
            camera.nearClipPlane = .035f;
            camera.cullingMask &= ~(1 << ViewModelLayer);

            var flashlight = new GameObject("Hand torch beam").transform;
            flashlight.SetParent(Eyes, false);
            flashlight.localPosition = new Vector3(.10f, -.13f, .075f);
            flashlight.localRotation = Quaternion.Euler(-1.5f, -.55f, 0);
            torch = flashlight.gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = beamAngle;
            torch.innerSpotAngle = 21;
            torch.range = 17;
            torch.intensity = torchStrength;
            torch.renderMode = LightRenderMode.ForcePixel;
            torch.shadows = LightShadows.Soft;
            torch.shadowStrength = .96f;
            torch.shadowBias = .07f;
            torch.shadowNormalBias = .19f;
            torch.shadowNearPlane = .10f;
            torch.color = new Color(1, .946f, .825f);
            torch.cullingMask &= ~(1 << ViewModelLayer);
            torch.cookie = SoftBeam();
            torch.enabled = false;
            ApplyHeight(StandingHeight);
        }

        internal void SetNightOptics(int night)
        {
            bool lastNight = night == 5;
            beamAngle = lastNight ? 81 : 65;
            torchStrength = lastNight ? 4.15f : 2.64f;
            torch.spotAngle = beamAngle;
            torch.innerSpotAngle = lastNight ? 32 : 21;
            torch.range = lastNight ? 24 : 17;
        }

        internal void AttachHeldTorch(GameObject model)
        {
            if (!model) return;
            heldTorch = model.transform;
            var mount = new GameObject("First person torch camera").transform;
            mount.SetParent(Eyes, false);
            handsCamera = mount.gameObject.AddComponent<Camera>();
            var worldCamera = Eyes.GetComponent<Camera>();
            handsCamera.depth = worldCamera.depth + 1;
            handsCamera.clearFlags = CameraClearFlags.Depth;
            handsCamera.cullingMask = 1 << ViewModelLayer;
            handsCamera.nearClipPlane = .035f;
            handsCamera.farClipPlane = 3;
            handsCamera.fieldOfView = 57;
            handsCamera.enabled = false;
            // The torch joins the world frame before tone mapping, so it shares the grade, grain and lens.
            if (worldCamera.TryGetComponent<NightCameraGrade>(out var grade)) grade.Overlay(handsCamera);
            var fill = new GameObject("Viewmodel light").AddComponent<Light>();
            fill.transform.SetParent(mount, false);
            fill.transform.localPosition = new Vector3(.30f, .27f, .34f);
            fill.type = LightType.Point;
            fill.color = new Color(.88f, .94f, 1);
            fill.range = 1.15f;
            fill.intensity = .38f;
            fill.cullingMask = 1 << ViewModelLayer;
            heldTorch.SetParent(mount, false);
            heldTorch.SetLocalPositionAndRotation(new Vector3(.23f, -.305f, .625f), Quaternion.Euler(4, -9, -13));
            SetTorchVisible(false);
        }

        internal void SetTorchVisible(bool visible)
        {
            equipmentRequested = visible;
            RefreshHandCamera();
        }

        internal void ApplyPreferences(NightPreferences preferences)
        {
            var camera = Eyes.GetComponent<Camera>();
            camera.fieldOfView = preferences.FieldOfView;
            if (camera.TryGetComponent<NightCameraGrade>(out var grade)) grade.Configure(preferences);
        }

        // A cheap reflector torch: a hot, slightly lopsided core, faint facet rings from the
        // stamped reflector, the shadow of the bulb filament and a wide dim spill.
        static Texture2D SoftBeam()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var random = new System.Random(5150);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var lens = new Vector2((x + .5f) * 2 / size - 1, (y + .5f) * 2 / size - 1);
                float radius = new Vector2(lens.x * 1.045f, lens.y * .985f).magnitude;
                float angle = Mathf.Atan2(lens.y, lens.x);
                float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, .985f, radius));
                var hot = lens - new Vector2(.035f, -.02f);
                float core = .60f * Mathf.Exp(-hot.sqrMagnitude * 9.2f);
                float spill = .30f * Mathf.Exp(-radius * radius * 1.53f);
                float lensRim = .034f * Mathf.Exp(-Mathf.Pow((radius - .295f) * 13f, 2));
                float facets = .024f * Mathf.Sin(radius * 41f + 1.3f) * Mathf.SmoothStep(.08f, .3f, radius) *
                    (1 - Mathf.SmoothStep(.55f, .8f, radius));
                float hotRing = .045f * Mathf.Exp(-Mathf.Pow((radius - .17f) * 21f, 2));
                float filament = 1 - .16f * Mathf.Exp(-radius * radius * 320f);
                float dents = 1 + .035f * Mathf.Sin(angle * 5 + radius * 9) + .02f * Mathf.Sin(angle * 11 - radius * 4);
                float grain = ((float)random.NextDouble() - .5f) * .012f;
                float beam = ((core + spill + lensRim + facets + hotRing) * filament * dents + grain) * edge;
                byte light = (byte)(Mathf.Clamp01(beam) * 255);
                pixels[y * size + x] = new Color32(light, light, light, light);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal void Tick(NightGame game, float dt, bool controls = true)
        {
            var options = game.Preferences;
            float yaw = controls ? Input.GetAxisRaw("Mouse X") * options.Sensitivity : 0;
            float look = controls ? Input.GetAxisRaw("Mouse Y") * options.Sensitivity : 0;
            if (InHideSpot)
            {
                AdvanceHiding(dt, yaw, look);
                return;
            }
            transform.Rotate(0, yaw, 0);
            pitch = Mathf.Clamp(pitch - look, -85, 85);
            Eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (controls) TickTorch(game, dt);
            else AdvanceTorch(game, dt);

            if (Vaulting)
            {
                TickVault(game, dt);
                return;
            }

            if (controls && Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            Vector2 input = controls ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            bool shift = controls && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            float stride = Move(input, shift, dt);
            UpdateFootsteps(game, stride);
            UpdateCamera(dt, options.CameraMotion);

            if (!NightWorld.ContainsPlayable(Feet))
            {
                SetFeet(lastGround, transform.eulerAngles.y);
                game.Notify("退回了可以落脚的地方。");
            }
        }

        internal float Move(Vector2 input, bool sprint, float dt)
        {
            Vector2 keys = Vector2.ClampMagnitude(input, 1);
            Sprinting = sprint && !CarryingLoad && !Crouched && !Exhausted && keys.sqrMagnitude > .01f && keys.y > -.2f;
            float speed = Crouched ? CrouchSpeed : Sprinting ? RunSpeed : WalkSpeed;
            if (CarryingLoad) speed *= .83f;
            var desired = (transform.right * keys.x + transform.forward * keys.y) * speed;
            if (desired.sqrMagnitude < .0001f) planarVelocity = Vector3.zero;
            else planarVelocity = Vector3.MoveTowards(planarVelocity, desired, 13 * dt);
            vertical = Body.isGrounded ? -2 : Mathf.Max(-15, vertical - 19 * dt);

            var start = Feet;
            var contacts = Body.Move((planarVelocity + Vector3.up * vertical) * dt);
            if ((contacts & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            Vector3 displacement = Feet - start;
            float walked = new Vector2(displacement.x, displacement.z).magnitude;
            bool moving = walked > dt * .20f;
            if (Body.isGrounded && NightWorld.ContainsPlayable(Feet)) lastGround = Feet + Vector3.up * .025f;
            UpdateStamina(Sprinting && moving, moving, dt);
            return walked;
        }

        internal void StrainAtWinch(float dt)
        {
            Stamina = Mathf.Max(0, Stamina - .143f * dt);
            if (Stamina <= .001f) Exhausted = true;
        }

        internal void RestAtWinch(float dt)
        {
            Stamina = Mathf.Min(1, Stamina + .21f * dt);
            if (Stamina >= .26f) Exhausted = false;
        }

        void UpdateStamina(bool running, bool moving, float dt)
        {
            if (running)
            {
                Stamina = Mathf.Max(0, Stamina - SprintDrainPerSecond * dt / (HaulTrained ? 1.25f : 1f));
                breathDelay = .85f;
                if (Stamina <= 0)
                {
                    Exhausted = true;
                    Sprinting = false;
                    planarVelocity = Vector3.ClampMagnitude(planarVelocity, WalkSpeed);
                }
                return;
            }
            breathDelay -= dt;
            if (breathDelay > 0) return;
            Stamina = Mathf.Min(1, Stamina + (moving ? .16f : .24f) * dt);
            if (Stamina >= .26f) Exhausted = false;
        }

        internal void ToggleCrouch()
        {
            if (Crouched && !CanStand(Feet)) return;
            Crouched = !Crouched;
            ApplyHeight(Crouched ? CrouchHeight : StandingHeight);
        }

        static bool CanStand(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * .64f,
            feet + Vector3.up * 1.43f, .23f, SceneMask, QueryTriggerInteraction.Ignore);

        void UpdateFootsteps(NightGame game, float stride)
        {
            if (!Body.isGrounded || stride <= .002f)
            {
                footDistance = 0;
                return;
            }
            footDistance += stride;
            float interval = Crouched ? .69f : Sprinting ? 1.02f : .81f;
            if (footDistance < interval) return;
            footDistance -= interval;
            game.Emit(Feet, Crouched ? .13f : Sprinting ? .57f : .33f, "step");
            game.StepOnBrineGlass(Feet, Crouched, Sprinting);
        }

        void UpdateCamera(float dt, float motion)
        {
            float speed = Body.isGrounded ? new Vector2(Body.velocity.x, Body.velocity.z).magnitude : 0;
            eyeHeight = Mathf.MoveTowards(eyeHeight, Crouched ? .41f : 1.60f, 4.4f * dt);
            bobPhase += speed * dt * Mathf.PI * 2 / 1.72f;
            float weight = Mathf.Clamp01(speed / WalkSpeed) * motion;
            Vector3 bob = new(Mathf.Cos(bobPhase) * .013f * weight, Mathf.Sin(bobPhase * 2) * .019f * weight, 0);
            Eyes.localPosition = Vector3.up * eyeHeight + bob;
            PoseGun(Mathf.Sin(bobPhase)*weight);
            if (heldTorch)
            {
                heldTorch.localPosition = new Vector3(.23f, -.305f, .625f) - bob * .45f;
                heldTorch.localRotation = Quaternion.Euler(4, -9 + Mathf.Cos(bobPhase) * weight * 1.3f, -13);
            }
        }

        void TickTorch(NightGame game, float dt)
        {
            SetTorchVisible(game.State.torch || game.State.brine.Live);
            if (Input.GetKeyDown(NightGame.TorchKey)) game.ToggleTorch();
            if (Input.GetKeyDown(KeyCode.R)) game.ReplaceCell();
            AdvanceTorch(game, dt);
        }

        internal void AdvanceTorch(NightGame game, float dt)
        {
            if (!TorchOn) return;
            float before = game.State.charge;
            game.State.charge = Mathf.Max(0, before - dt);
            float charge = game.State.charge;
            if (charge <= 0)
            {
                SetTorch(false);
                game.Notify("灯丝红了一下，灭了。");
                return;
            }

            float settled = 1;
            if (torchWarmupProgress < 1)
            {
                torchWarmupProgress = Mathf.MoveTowards(torchWarmupProgress, 1, dt / TorchWarmup);
                settled = Mathf.SmoothStep(0, 1, torchWarmupProgress);
                torch.spotAngle = Mathf.Lerp(beamAngle + 4, beamAngle, settled);
            }
            float lowCharge = 1 - Mathf.InverseLerp(0, 26, charge);
            float output = Mathf.Lerp(1, .52f, lowCharge);
            // A weak cell drifts below its normal output without a full blackout or a repeated flash.
            if (lowCharge > 0)
                output *= 1 - lowCharge * Mathf.Lerp(.025f, .13f, Mathf.PerlinNoise(Time.time * .94f, 8.3f));
            torch.intensity = torchStrength * output * Mathf.Lerp(.26f, 1, settled);
            if (before > 36 && charge <= 36) game.Notify("光圈开始发颤了。");
        }

        void ApplyHeight(float height)
        {
            Body.stepOffset = height < 1 ? .18f : .31f;
            Body.height = height;
            Body.center = Vector3.up * (height / 2);
        }

        // Preview stills: hold the torch and eye height where play would, without reading input.
        internal void SettleView(float dt) => UpdateCamera(dt, 0);

        internal void LookDown(float degrees)
        {
            pitch = degrees;
            Eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        internal void SetTorch(bool on)
        {
            if (torch.enabled == on) return;
            torch.enabled = on;
            if (!on) return;

            torchWarmupProgress = 0;
            torch.spotAngle = beamAngle + 4;
            torch.intensity = torchStrength * .26f;
        }

        internal bool Vault(Vector3 destination)
        {
            if (!NightWorld.ContainsPlayable(destination) ||
                !Physics.Raycast(destination + Vector3.up * .26f, Vector3.down, out var floor, .56f, SceneMask, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 landing = floor.point + Vector3.up * .055f;
            if (Physics.CheckCapsule(landing + Vector3.up * .31f, landing + Vector3.up * .58f, .23f,
                SceneMask, QueryTriggerInteraction.Ignore)) return false;
            Body.enabled = false;
            vaultStart = Feet;
            vaultEnd = landing;
            vaultTime = .001f;
            vertical = 0;
            Sprinting = false;
            planarVelocity = Vector3.zero;
            return true;
        }

        void TickVault(NightGame game, float dt)
        {
            vaultTime = Mathf.Min(.46f, vaultTime + dt);
            float t = vaultTime / .46f;
            transform.position = Vector3.Lerp(vaultStart, vaultEnd, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .82f);
            Eyes.localPosition = Vector3.up * eyeHeight;
            if (t < 1) return;

            if (!Crouched && !CanStand(Feet))
            {
                Crouched = true;
                ApplyHeight(CrouchHeight);
            }
            Body.enabled = true;
            vaultTime = 0;
            lastGround = Feet;
            game.Emit(Feet, game.LandingNoise, "land");
        }

        void SetFeet(Vector3 position, float yaw)
        {
            ResetHiding();
            Body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            vertical = 0;
            pitch = 0;
            vaultTime = 0;
            footDistance = 0;
            planarVelocity = Vector3.zero;
            Sprinting = false;
            Crouched = false;
            ApplyHeight(StandingHeight);
            eyeHeight = 1.60f;
            Eyes.localPosition = Vector3.up * eyeHeight;
            Eyes.localRotation = Quaternion.identity;
            Body.enabled = true;
        }

        internal void ResetPosition(Vector3 position, float yaw)
        {
            Stamina = 1;
            Exhausted = false;
            breathDelay = 0;
            lastGround = position;
            SetFeet(position, yaw);
        }

        void OnDestroy()
        {
            if (torch && torch.cookie) Destroy(torch.cookie);
            if (projectorFinishes!=null) foreach(var finish in projectorFinishes) Destroy(finish);
        }
    }
}
