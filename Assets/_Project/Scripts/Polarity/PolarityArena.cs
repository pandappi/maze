using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MazeParty.Polarity
{
    internal sealed class PolarityArena
    {
        public const int FloorLayer = 6;
        public const int WallLayer = 7;
        public const int PlayerLayer = 8;
        public const int KeyLayer = 9;
        private const int BoundaryLayer = 11;
        public const int WallSupportMask = WallMask | (1 << BoundaryLayer);
        public const int FloorMask = 1 << FloorLayer;
        public const int WallMask = 1 << WallLayer;
        public const int EnvironmentMask = FloorMask | WallMask;
        public const int ShotMask = EnvironmentMask | (1 << PlayerLayer) | (1 << KeyLayer);

        public readonly Transform Root;
        public readonly Vector3[] Spawns;
        public readonly Vector3[] Drops;
        public readonly Vector3[] Exits;
        public readonly Vector3[] Stations;
        public readonly Material NorthField;
        public readonly Material SouthField;
        public readonly Material Preview;
        public readonly Material NorthMarker;
        public readonly Material SouthMarker;
        public readonly Material NeutralMarker;
        public readonly float HalfSize;
        private readonly Mesh RingMesh;
        public readonly AudioClip RepulseSound = Resources.Load<AudioClip>("PolarityAudio/Repulse");
        public readonly AudioClip LandSound = Resources.Load<AudioClip>("PolarityAudio/Land");
        public readonly Material ContactShadow;
        private readonly Texture2D shadowTexture;
        private readonly Material wallTrim;
        public static readonly Vector3 TrainingShotPoint = new(0f, 0f, -6f);

        public readonly List<TextMesh> Labels = new();

        private readonly List<Material> materials = new();
        private readonly Material wall;
        private readonly Material floor;
        private readonly Material blue;
        private readonly Material orange;
        private readonly Material white;
        private readonly PhysicsMaterial capsuleSurface = new("Rabbit capsule")
        {
            dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum
        };

        public PolarityArena(Transform parent, int seed, bool randomMaze, float fieldOpacity)
        {
            Root = new GameObject("Polarity Arena").transform;
            Root.SetParent(parent, false);
            wall = Paint(new Color(0.66f, 0.72f, 0.77f));
            floor = Paint(new Color(0.31f, 0.36f, 0.39f));
            blue = Paint(new Color(0.20f, 0.67f, 0.72f));
            orange = Paint(new Color(0.99f, 0.69f, 0.24f));
            white = Paint(new Color(0.89f, 0.92f, 0.96f));
            NorthMarker = Paint(new Color(1f, 0.24f, 0.29f), unlit: true);
            SouthMarker = Paint(new Color(0.22f, 0.56f, 1f), unlit: true);
            NeutralMarker = Paint(new Color(1f, 0.90f, 0.49f), unlit: true);
            NorthField = Paint(new Color(1f, 0.19f, 0.29f, fieldOpacity), transparent: true);
            SouthField = Paint(new Color(0.14f, 0.48f, 1f, fieldOpacity), transparent: true);
            Preview = Paint(new Color(0.85f, 0.96f, 1f, 0.07f), transparent: true);
            wallTrim = Paint(new Color(0.22f, 0.36f, 0.40f));
            RingMesh = BuildRing();
            shadowTexture = BuildShadowTexture();
            ContactShadow = Paint(new Color(0.06f, 0.09f, 0.11f, 0.55f), transparent: true);
            ContactShadow.mainTexture = shadowTexture;
            if (randomMaze)
            {
                HalfSize = 25f;
                var random = new System.Random(seed);
                BuildMaze(random);
                Spawns = new[] { Cell(1, 1), Cell(8, 8), Cell(1, 8), Cell(8, 1) };
                Exits = new[] { Cell(0, 6), Cell(9, 3), Cell(6, 9), Cell(3, 0) };
                Stations = new[] { Cell(2, 2), Cell(7, 7), Cell(2, 7), Cell(7, 2), Cell(5, 5) };
                Drops = new[] { Cell(4, 4), Cell(5, 4), Cell(4, 5), Cell(6, 6), Cell(3, 3) };
            }
            else
            {
                HalfSize = 15f;
                Wall("West Divider", new Vector3(-4f, 1.6f, 0.5f), new Vector3(0.35f, 3.2f, 9f));
                Wall("East Divider", new Vector3(4f, 1.6f, 0f), new Vector3(0.35f, 3.2f, 9f));
                Wall("North Divider", new Vector3(7f, 1.6f, 6.5f), new Vector3(4f, 3.2f, 0.35f));
                BuildTrainingLane();
                Spawns = new[] { new Vector3(0f, 0.03f, -10f), new Vector3(6f, 0.03f, 4f) };
                Exits = new[] { new Vector3(-9f, 0f, -8f), new Vector3(9f, 0f, 8f), new Vector3(9f, 0f, -8f) };
                Stations = new[] { new Vector3(-6.8f, 0f, -4f), new Vector3(6.4f, 0f, 2.5f), new Vector3(-7f, 0f, 5f) };
                Drops = new[] { new Vector3(0f, 0f, 7.8f), new Vector3(-7f, 0f, -1f), new Vector3(7f, 0f, 1f) };
            }

            float size = HalfSize * 2f;
            Piece("Ground", PrimitiveType.Cube, Root, new Vector3(0f, -0.15f, 0f),
                new Vector3(size, 0.30f, size), floor, FloorLayer);
            Boundary(Vector3.right, size);
            Boundary(Vector3.left, size);
            Boundary(Vector3.forward, size);
            Boundary(Vector3.back, size);
            foreach (Vector3 point in Exits)
            {
                Piece("Exit Pad", PrimitiveType.Cylinder, Root, point + Vector3.up * 0.04f,
                    new Vector3(2.1f, 0.04f, 2.1f), blue);
                Piece("Exit Beacon", PrimitiveType.Cube, Root, point + Vector3.up * 1.05f,
                    new Vector3(0.22f, 2.1f, 0.22f), blue);
                Label("EXIT", point + Vector3.up * 2.3f, Color.cyan);
            }

            foreach (Vector3 point in Stations)
            {
                Piece("Flip Station", PrimitiveType.Cylinder, Root, point + Vector3.up * 0.23f,
                    new Vector3(0.8f, 0.23f, 0.8f), orange);
                Label("N/S", point + Vector3.up * 0.8f, Color.yellow);
            }
        }

        public PolarityPlayer CreatePlayer(int index, string name, Pole pole, PolaritySettings settings, CrewMember member)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(Root, false);
            root.position = Spawns[index];
            root.gameObject.layer = PlayerLayer;
            CapsuleCollider capsule = root.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * 0.9f;
            capsule.height = 1.8f;
            capsule.radius = 0.28f;
            capsule.sharedMaterial = capsuleSurface;
            Rigidbody body = root.gameObject.AddComponent<Rigidbody>();
            body.mass = 70f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var figure = new PolarityFigure(root, member, this);
            return new PolarityPlayer(body, figure, pole, settings);
        }

        public Material Marker(Pole pole) => pole == Pole.North ? NorthMarker : pole == Pole.South ? SouthMarker : NeutralMarker;

        public GameObject CreateKey(Vector3 position, Pole pole)
        {
            var key = Piece("Polarity Key", PrimitiveType.Cube, Root, position,
                new Vector3(0.50f, 0.16f, 0.20f), Marker(pole), KeyLayer);
            var bow = Ring("Key bow", key.transform, NeutralMarker);
            bow.transform.localPosition = Vector3.left * 0.69f;
            bow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // The key root is scaled to its pickup collider. Keep the bow circular in world space.
            bow.transform.localScale = new Vector3(0.56f, 1f, 1.75f);
            var back = Ring("Key bow back", bow.transform, NeutralMarker);
            back.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                Piece("Key tooth", PrimitiveType.Cube, key.transform, new Vector3(0.16f + 0.30f * i, -0.65f, 0f),
                    new Vector3(0.18f, 1.1f, 0.80f), NeutralMarker);
            }
            return key;
        }

        public static GameObject Piece(string name, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, int colliderLayer = -1)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            MeshRenderer mesh = obj.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = material;
            Collider collider = obj.GetComponent<Collider>();
            if (colliderLayer < 0)
            {
                collider.enabled = false;
                Object.Destroy(collider);
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                obj.layer = colliderLayer;
            }
            return obj;
        }

        private Material Paint(Color color, bool unlit = false, bool transparent = false)
        {
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(transparent && !urp ? "Sprites/Default"
                : urp ? (unlit || transparent ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")
                : unlit ? "Unlit/Color" : "Standard");
            Material material = new Material(shader);
            material.color = color;
            materials.Add(material);
            if (urp && transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return material;
        }

        public void Dispose()
        {
            Object.Destroy(capsuleSurface);
            Object.Destroy(shadowTexture);
            Object.Destroy(RingMesh);
            foreach (Material material in materials)
            {
                Object.Destroy(material);
            }
        }

        private void Label(string caption, Vector3 position, Color color)
        {
            TextMesh text = new GameObject(caption).AddComponent<TextMesh>();
            text.transform.SetParent(Root, false);
            text.transform.localPosition = position;
            text.text = caption;
            text.characterSize = 0.11f;
            text.fontSize = 42;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = color;
            Labels.Add(text);
        }

        private void Boundary(Vector3 direction, float size)
        {
            Vector3 width = direction.x == 0f ? new Vector3(size, 3.2f, 0.36f) : new Vector3(0.36f, 3.2f, size);
            Wall("Outer Wall", direction * HalfSize + Vector3.up * 1.6f, width);
            // Camera rays ignore this extension, while bodies cannot jump out.
            GameObject limit = new GameObject("Outer Boundary") { layer = BoundaryLayer };
            limit.transform.SetParent(Root, false);
            limit.transform.localPosition = direction * (HalfSize + 0.3f) + Vector3.up * 6.5f;
            limit.AddComponent<BoxCollider>().size = new Vector3(width.x, 13f, width.z);
        }

        private void Wall(string name, Vector3 point, Vector3 scale)
        {
            Piece(name, PrimitiveType.Cube, Root, point, scale, wall, WallLayer);
            Vector3 trim = new Vector3(scale.x + 0.022f, 0.13f, scale.z + 0.022f);
            Piece("Top stripe", PrimitiveType.Cube, Root, point + Vector3.up * (scale.y * 0.5f - 0.14f), trim, wallTrim);
        }

        private void BuildTrainingLane()
        {
            // Gaps between the rails frame the key from the low follow camera.
            Wall("Vault rail", new Vector3(0f, 1.34f, -3f), new Vector3(5.2f, 0.24f, 0.25f));
            Piece("Vault sill", PrimitiveType.Cube, Root, new Vector3(0f, 0.16f, -3f),
                new Vector3(5.2f, 0.32f, 0.36f), wallTrim, WallLayer);
            foreach (float side in new[] { -1f, 1f })
            {
                Wall("Rail support", new Vector3(side * 2.48f, 0.72f, -3f), new Vector3(0.25f, 1.44f, 0.36f));
                for (int i = 0; i < 4; i++)
                {
                    Piece("Run-up mark", PrimitiveType.Cube, Root, TrainingShotPoint + new Vector3(side * 0.98f, 0.009f, -i * 0.85f),
                        new Vector3(0.10f, 0.012f, 0.40f), white);
                }
                var arrow = Piece("Aim chevron", PrimitiveType.Cube, Root, TrainingShotPoint + new Vector3(side * 0.27f, 0.012f, 0f),
                    new Vector3(0.15f, 0.014f, 0.83f), NeutralMarker);
                arrow.transform.localRotation = Quaternion.Euler(0f, -side * 45f, 0f);
            }
        }

        public GameObject Ring(string name, Transform parent, Material material)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = RingMesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return item;
        }

        private static Mesh BuildRing()
        {
            const int segments = 48;
            var vertices = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector3 rim = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                int inner = i * 2;
                int next = (inner + 2) % vertices.Length;
                vertices[inner] = rim * 0.88f;
                vertices[inner + 1] = rim;
                int t = i * 6;
                triangles[t] = inner;
                triangles[t + 1] = next;
                triangles[t + 2] = inner + 1;
                triangles[t + 3] = next;
                triangles[t + 4] = next + 1;
                triangles[t + 5] = inner + 1;
            }
            var mesh = new Mesh { name = "Magnetic ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Texture2D BuildShadowTexture()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Contact shadow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 radius = (new Vector2(x + 0.5f, y + 0.5f) / size - Vector2.one * 0.5f) * 2f;
                float opacity = 1f - Mathf.SmoothStep(0f, 1f, radius.magnitude);
                pixels[y * size + x] = new Color(1f, 1f, 1f, opacity);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Vector3 Cell(int x, int z) => new Vector3((x - 4.5f) * 5f, 0f, (z - 4.5f) * 5f);

        private void BuildMaze(System.Random random)
        {
            const int size = 10;
            var visited = new bool[size, size];
            var openEdges = new HashSet<(Vector2Int, Vector2Int)>();
            var stack = new Stack<Vector2Int>();
            var options = new List<Vector2Int>(4);
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            stack.Push(Vector2Int.zero);
            visited[0, 0] = true;
            while (stack.Count > 0)
            {
                Vector2Int cell = stack.Peek();
                options.Clear();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = cell + direction;
                    if (next.x >= 0 && next.x < size && next.y >= 0 && next.y < size && !visited[next.x, next.y])
                    {
                        options.Add(next);
                    }
                }
                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                Vector2Int chosen = options[random.Next(options.Count)];
                visited[chosen.x, chosen.y] = true;
                openEdges.Add((cell, chosen));
                openEdges.Add((chosen, cell));
                stack.Push(chosen);
            }

            for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
            {
                var cell = new Vector2Int(x, z);
                Vector3 center = Cell(x, z) + Vector3.up * 1.6f;
                if (x + 1 < size && !openEdges.Contains((cell, cell + Vector2Int.right)) && random.NextDouble() >= 0.27)
                {
                    Wall("Maze Divider", center + Vector3.right * 2.5f, new Vector3(0.35f, 3.2f, 5.35f));
                }
                if (z + 1 < size && !openEdges.Contains((cell, cell + Vector2Int.up)) && random.NextDouble() >= 0.27)
                {
                    Wall("Maze Divider", center + Vector3.forward * 2.5f, new Vector3(5.35f, 3.2f, 0.35f));
                }
            }
        }
    }
}
