using System;
using PhamNhanVanDao.World;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.SkillTrial
{
    // Positions in the trial are measured on the 1008 x 568 practice surface.
    internal sealed class TrialStage : IDisposable
    {
        private const float Pixels = 54f;
        private const float Pitch = 31f;
        private const int StageLayer = 30;
        private static readonly float Foreshortening = Mathf.Sin(Pitch * Mathf.Deg2Rad);
        private readonly Camera camera;
        private readonly Material ground;
        private readonly Fighter disciple, opponent, companion;
        private readonly Fighter[] flanks = new Fighter[2];
        private readonly Dictionary<string, Fighter> spirits = new();
        public RenderTexture Surface { get; }
        public Vector2 Hilt => Project(disciple.Hand.position);
        public Vector2 Tip => Project(disciple.Hand.position + disciple.Hand.rotation * disciple.Tip);
        public readonly TrialRelics Relics;
        public float Sky => Relics.Sky(SkillTempo.Clock);

        public TrialStage(Transform parent, Texture arena, int sword, Treasure weapon)
        {
            var stage = new GameObject("Võ đài 3D").transform;
            stage.SetParent(parent, false);
            var cameraObject = new GameObject("Máy quay võ đài", typeof(Camera));
            cameraObject.transform.SetParent(stage, false);
            camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 284f / Pixels;
            camera.aspect = 1008f / 568f;
            camera.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
            camera.transform.position = -camera.transform.forward * 24;
            camera.cullingMask = 1 << StageLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.04f,.08f,.10f);
            camera.depth = -5;
            Surface = new RenderTexture(2016, 1136, 24, RenderTextureFormat.ARGB32) { name = "Sân luyện 3D" };
            camera.targetTexture = Surface;
            var shader = Resources.Load<Shader>("SkillTrial/TrainingHall");
            ground = new Material(shader) { mainTexture = arena };
            ground.SetFloat("_Backdrop", 1);
            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(backdrop.GetComponent<Collider>());
            backdrop.layer = StageLayer;
            backdrop.name = "Nền võ đài";
            backdrop.transform.SetParent(stage, false);
            backdrop.transform.SetPositionAndRotation(camera.transform.forward * 13f, camera.transform.rotation);
            backdrop.transform.localScale = new Vector3(1008f / Pixels, 568f / Pixels, 1);
            backdrop.GetComponent<Renderer>().sharedMaterial = ground;
            Relics = new TrialRelics(camera, sword, weapon);
            ground.SetVector("_SealGeometry",Relics.SealGeometry);
            disciple = new Fighter(stage, "Disciple", shader);
            opponent = new Fighter(stage, PeakTraining.Mission==ChapterStep.Tiger ? "Tiger" : "Sparring", shader);
            companion = new Fighter(stage, "Companion", shader);
        }

        private Vector2 Project(Vector3 point)
        {
            Vector3 viewport = camera.WorldToViewportPoint(point);
            return new Vector2((viewport.x - .5f) * 1008, (viewport.y - .5f) * 568);
        }

        public void Animate(Vector2 player, Vector2 direction, string clip, float phase,
            Vector2 dummy, float hurt, float attack, bool dead, Vector2 ally, bool hidden)
        {
            ground.SetVector("_PlayerFoot", new Vector4(player.x, player.y, Mathf.Clamp01(Relics.Elevation/120)));
            ground.SetVector("_TargetFoot", new Vector4(dummy.x, dummy.y));
            ground.SetVector("_AllyFoot", new Vector4(ally.x, ally.y));
            float sky=Sky;
            ground.SetVector("_Sky",new Vector4(sky,Time.time,0,0));
            ground.SetVector("_Myriad",Vector4.zero);
            opponent.Show(sky<.79f);
            companion.Show(sky<.79f);
            Vector2 hero=Vector2.Lerp(player,new Vector2(0,-137+68*phase),sky);
            bool side = Relics.SideCast;
            if (side)
            {
                direction = Vector2.right;
                // Hold the summoning gesture, then extend the palm as the formation releases.
                float age = Relics.CastAge;
                if (age < 4.45f)
                {
                    clip = "SwordWard";
                    phase = .06f+.55f*Mathf.SmoothStep(0,1,age/4.45f);
                }
                else
                {
                    clip = "SwordPalm";
                    phase = .16f + .23f*Mathf.SmoothStep(0,1,(age-4.45f)/.67f)
                        + .09f*Mathf.Sin(7*age) + .57f*Mathf.SmoothStep(0,1,(age-9.65f)/.32f);
                }
            }
            disciple.Pose(hero,Vector2.Lerp(direction,new Vector2(.13f,-1),sky),sky>.5f?"SwordCall":clip,phase,Relics.Elevation/(Pixels*Mathf.Cos(Pitch*Mathf.Deg2Rad)),profile:side);
            bool unarmed = clip is "SwordScatter" or "SwordPlant" or
                "SwordThrow" or "SwordCall" or "SwordWard" or "SwordPalm" or "SwordBrace";
            disciple.Lift(sky);
            disciple.Hand.localScale=Vector3.one*.001f;
            Relics.Animate(SkillTempo.Clock,Hilt,Tip,!unarmed && sky<.56f,clip is "Idle" or "Run");
            disciple.Material.SetColor("_Tint", hidden ? new Color(.16f,.43f,.58f) : Color.white);
            string reaction = dead ? "Death" : hurt > 0 ? "Hit" : attack > 0 ? "Attack" : "Idle";
            float progress = dead ? 1 : hurt > 0 ? 1 - hurt / .4f : attack > 0 ?
                1 - attack / .68f : Mathf.Repeat(Time.time * .57f, 1);
            Vector2 recoil = (dummy - player).normalized * (Mathf.Sin(Mathf.Clamp01(hurt / .4f) * Mathf.PI) * 14);
            if (PeakTraining.Mission==ChapterStep.Tiger)
            {
                opponent.Show(!dead && sky<.79f);
                float leap=attack>0 ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(attack/.68f)) : 0;
                opponent.Pose(dummy+recoil+(player-dummy)*(.35f*leap),player-dummy,"Idle",Mathf.Repeat(Time.time*1.5f,1),leap*.43f);
            }
            else opponent.Pose(dummy + recoil, player - dummy, reaction, progress);
            opponent.Material.SetFloat("_Flash", Mathf.Clamp01((hurt - .25f) * 5));
            companion.Pose(ally, new Vector2(.4f, -.96f), "Idle", Mathf.Repeat(Time.time * .44f, 1));
        }

        public void Flank(int index, bool visible, Vector2 foot, Vector2 player, float hurt, bool dead)
        {
            ground.SetVector(index==0 ? "_FlankA" : "_FlankB",new Vector4(foot.x,foot.y,visible ? 1 : 0));
            if (!visible)
            {
                flanks[index]?.Show(false);
                return;
            }
            Fighter fighter = flanks[index] ??= new Fighter(camera.transform.parent,"Sparring",disciple.Material.shader);
            fighter.Show(true);
            fighter.Material.SetColor("_Tint", index==0 ? new Color(.62f,.88f,1) : new Color(1,.76f,.53f));
            fighter.Material.SetFloat("_Flash",Mathf.Clamp01(hurt*11)*.47f);
            fighter.Pose(foot,player-foot,dead ? "Death" : "Idle",dead ? 1 : Mathf.Repeat(Time.time*.57f+index*.35f,1));
        }

        public void Spirits(string beast, Vector2 foot, Vector2 facing, float elevation,
            Vector2? shadow, Vector2 direction)
        {
            foreach (var pair in spirits)
                pair.Value.Show(pair.Key == beast || pair.Key == "Disciple" && shadow.HasValue);
            if (beast != null)
                Spirit(beast).Pose(foot, facing, "Idle", Mathf.Repeat(Time.time * 1.35f, 1), elevation);
            ground.SetVector("_BeastFoot", new Vector4(foot.x, foot.y, beast == null ? 0 : 1 / (1 + elevation)));
            if (shadow.HasValue)
            {
                Fighter copy = Spirit("Disciple");
                copy.Material.SetColor("_Tint", new Color(.38f,.20f,.68f));
                copy.Pose(shadow.Value, direction, "Idle", Mathf.Repeat(Time.time * .46f, 1));
            }
        }

        private Fighter Spirit(string id)
        {
            if (!spirits.TryGetValue(id, out Fighter fighter))
                spirits[id] = fighter = new Fighter(camera.transform.parent, id, disciple.Material.shader);
            return fighter;
        }

        public void Dispose()
        {
            camera.targetTexture = null;
            Surface.Release();
            Object.Destroy(Surface);
            Object.Destroy(ground);
            Relics.Dispose();
            disciple.Dispose();
            opponent.Dispose();
            foreach (var flank in flanks) flank?.Dispose();
            companion.Dispose();
            foreach (var spirit in spirits.Values) spirit.Dispose();
        }

        private sealed class Fighter : IDisposable
        {
            // Blender exports bind poses, weighted vertices, triangle indices, then sampled bone poses.
            private readonly struct Joint
            {
                public readonly Vector3 Position;
                public readonly Quaternion Rotation;

                public Joint(BinaryReader data)
                {
                    Position = ReadPoint(data);
                    Rotation = new Quaternion(data.ReadSingle(), data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                }
            }

            private readonly Transform root;
            private readonly Transform[] bones;
            private readonly Dictionary<string, Joint[]> clips = new();
            private readonly Mesh mesh;
            private string previousClip;
            private float transition;
            public readonly Material Material;
            public readonly Transform Hand;
            public readonly Vector3 Tip;

            public Fighter(Transform parent, string id, Shader shader)
            {
                root = new GameObject(id, typeof(SkinnedMeshRenderer)).transform;
                root.gameObject.layer = StageLayer;
                root.SetParent(parent, false);
                var asset = Resources.Load<TextAsset>("SkillTrial/" + id);
                using var data = new BinaryReader(new MemoryStream(asset.bytes));
                bones = new Transform[data.ReadInt32()];
                var bind = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; ++i)
                {
                    bones[i] = new GameObject(data.ReadString()).transform;
                    bones[i].SetParent(root, false);
                    if (bones[i].name == "Weapon.R") Hand = bones[i];
                    var bone = new Joint(data);
                    bind[i] = Matrix4x4.TRS(bone.Position, bone.Rotation, Vector3.one).inverse;
                }
                Tip = ReadPoint(data);
                int count = data.ReadInt32();
                var vertices = new Vector3[count];
                var colors = new Color[count];
                var weights = new BoneWeight[count];
                for (int i = 0; i < count; ++i)
                {
                    vertices[i] = ReadPoint(data);
                    colors[i] = new Color(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = data.ReadByte(), weight0 = data.ReadSingle(),
                        boneIndex1 = data.ReadByte(), weight1 = data.ReadSingle(),
                        boneIndex2 = data.ReadByte(), weight2 = data.ReadSingle(),
                        boneIndex3 = data.ReadByte(), weight3 = data.ReadSingle()
                    };
                }
                var triangles = new int[data.ReadInt32()];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = data.ReadUInt16();
                mesh = new Mesh { name = id, vertices = vertices, colors = colors, triangles = triangles,
                    bindposes = bind, boneWeights = weights };
                mesh.RecalculateNormals();
                Material = new Material(shader);
                var skin = root.GetComponent<SkinnedMeshRenderer>();
                skin.bones = bones;
                skin.rootBone = root;
                skin.sharedMesh = mesh;
                skin.sharedMaterial = Material;
                skin.localBounds = new Bounds(Vector3.up, Vector3.one * 9);
                int clipCount = data.ReadInt32();
                for (int i = 0; i < clipCount; ++i)
                {
                    string key = data.ReadString();
                    var samples = new Joint[data.ReadInt32() * bones.Length];
                    for (int n = 0; n < samples.Length; n++) samples[n] = new Joint(data);
                    clips.Add(key, samples);
                }
            }

            private static Vector3 ReadPoint(BinaryReader data) =>
                new(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());

            public void Lift(float sky)
            {
                // Advance along the viewing axis to keep the summoner in front of the distant coil.
                root.position += Quaternion.Euler(Pitch,0,0)*Vector3.back*(sky*4.7f);
            }

            public void Show(bool visible)
            {
                if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            }

            public void Pose(Vector2 point, Vector2 direction, string name, float phase, float elevation = 0, bool profile = false)
            {
                root.position = new Vector3(point.x, elevation * Pixels, point.y / Foreshortening) / Pixels;
                if (direction.sqrMagnitude > .001f)
                {
                    var facing = Quaternion.LookRotation(new Vector3(-direction.x, 0, -direction.y / Foreshortening));
                    // Tilt the rig into the orthographic image plane, keeping the feet fixed.
                    if (profile) facing = Quaternion.Euler(Pitch,0,0)*facing;
                    root.rotation = previousClip == null || profile ? facing :
                        Quaternion.RotateTowards(root.rotation, facing, Time.deltaTime * 1380);
                }
                if (name != previousClip) transition = previousClip == null ? 1 : 0;
                previousClip = name;
                transition = Mathf.Min(1, transition + Time.deltaTime * 12);
                Joint[] samples = clips[name];
                int last = samples.Length / bones.Length - 1;
                float frame = Mathf.Clamp01(phase) * last;
                int at = Mathf.FloorToInt(frame);
                int next = Mathf.Min(last, at + 1);
                for (int i = 0; i < bones.Length; i++)
                {
                    Joint a = samples[at * bones.Length + i], b = samples[next * bones.Length + i];
                    var pos = Vector3.Lerp(a.Position, b.Position, frame - at);
                    var rot = Quaternion.Slerp(a.Rotation, b.Rotation, frame - at);
                    Transform bone = bones[i];
                    bone.SetLocalPositionAndRotation(Vector3.Lerp(bone.localPosition, pos, transition),
                        Quaternion.Slerp(bone.localRotation, rot, transition));
                }
            }

            public void Dispose()
            {
                Object.Destroy(mesh);
                Object.Destroy(Material);
            }
        }
    }
}

