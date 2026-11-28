using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Procedural low-poly 3D mesh library creating distinct, recognizable recycling scrap
    /// silhouettes (toothed gears, hollow tires, necked bottles, ribbed drums, jagged shards,
    /// flared shredder pans, trapezoid ingots, and hexagonal pellets) instead of plain cubes.
    /// </summary>
    public static class ScrapMeshLibrary
    {
        private static Mesh _gearMesh;
        private static Mesh _tireMesh;
        private static Mesh _bottleMesh;
        private static Mesh _drumMesh;
        private static Mesh _shardMesh;
        private static Mesh _panMesh;
        private static Mesh _ingotMesh;
        private static Mesh _hexPelletMesh;

        public static Mesh GearMesh => _gearMesh != null ? _gearMesh : (_gearMesh = BuildGearMesh("Mesh_ScrapGear", 8, 0.165f, 0.118f, 0.045f, 0.070f));
        public static Mesh TireMesh => _tireMesh != null ? _tireMesh : (_tireMesh = BuildTorusMesh("Mesh_ScrapTire", 14, 8, 0.125f, 0.048f));
        public static Mesh BottleMesh => _bottleMesh != null ? _bottleMesh : (_bottleMesh = BuildLatheBottleMesh("Mesh_ScrapBottle"));
        public static Mesh DrumMesh => _drumMesh != null ? _drumMesh : (_drumMesh = BuildRibbedDrumMesh("Mesh_ScrapDrum"));
        public static Mesh ShardMesh => _shardMesh != null ? _shardMesh : (_shardMesh = BuildShardMesh("Mesh_ScrapShard"));
        public static Mesh PanMesh => _panMesh != null ? _panMesh : (_panMesh = BuildFlaredPanMesh("Mesh_ScrapPan"));
        public static Mesh IngotMesh => _ingotMesh != null ? _ingotMesh : (_ingotMesh = BuildTrapezoidIngotMesh("Mesh_ScrapIngot"));
        public static Mesh HexPelletMesh => _hexPelletMesh != null ? _hexPelletMesh : (_hexPelletMesh = BuildHexPrismMesh("Mesh_ScrapHexPellet", 0.085f, 0.075f));

        public static void OverrideCachedMeshes(
            Mesh gear, Mesh tire, Mesh bottle, Mesh drum,
            Mesh shard, Mesh pan, Mesh ingot, Mesh hexPellet)
        {
            if (gear != null) _gearMesh = gear;
            if (tire != null) _tireMesh = tire;
            if (bottle != null) _bottleMesh = bottle;
            if (drum != null) _drumMesh = drum;
            if (shard != null) _shardMesh = shard;
            if (pan != null) _panMesh = pan;
            if (ingot != null) _ingotMesh = ingot;
            if (hexPellet != null) _hexPelletMesh = hexPellet;
        }

        private class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<int> _tris = new List<int>();
            private readonly List<Vector2> _uvs = new List<Vector2>();

            public void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(c);
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(0.5f, 1f));
                _tris.Add(i);
                _tris.Add(i + 1);
                _tris.Add(i + 2);
            }

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(c);
                _verts.Add(d);
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(1f, 1f));
                _uvs.Add(new Vector2(0f, 1f));
                _tris.Add(i);
                _tris.Add(i + 1);
                _tris.Add(i + 2);
                _tris.Add(i);
                _tris.Add(i + 2);
                _tris.Add(i + 3);
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(_verts);
                m.SetTriangles(_tris, 0);
                m.SetUVs(0, _uvs);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        public static Mesh BuildGearMesh(string name, int teeth, float outerR, float rootR, float holeR, float thickness)
        {
            var mb = new MeshBuilder();
            int steps = teeth * 4;
            float halfT = thickness * 0.5f;

            for (int i = 0; i < steps; i++)
            {
                float a0 = (i / (float)steps) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)steps) * Mathf.PI * 2f;

                int phase = i % 4;
                float r0 = (phase == 1 || phase == 2) ? outerR : rootR;
                float r1 = (phase == 1 || phase == 2) ? outerR : rootR;

                if (phase == 1) r0 = rootR;
                if (phase == 3) { r0 = outerR; r1 = rootR; }
                // Clean square-tooth alternation per quarter segment:
                bool isTip = phase == 1 || phase == 2;
                float radA = isTip ? outerR : rootR;
                float radB = isTip ? outerR : rootR;
                if (phase == 1) radA = outerR;

                // Top face sector
                Vector3 hi0 = new Vector3(Mathf.Cos(a0) * holeR, halfT, Mathf.Sin(a0) * holeR);
                Vector3 hi1 = new Vector3(Mathf.Cos(a1) * holeR, halfT, Mathf.Sin(a1) * holeR);
                Vector3 ho0 = new Vector3(Mathf.Cos(a0) * radA, halfT, Mathf.Sin(a0) * radA);
                Vector3 ho1 = new Vector3(Mathf.Cos(a1) * radB, halfT, Mathf.Sin(a1) * radB);
                mb.AddQuad(hi0, hi1, ho1, ho0);

                // Bottom face sector
                Vector3 bi0 = new Vector3(hi0.x, -halfT, hi0.z);
                Vector3 bi1 = new Vector3(hi1.x, -halfT, hi1.z);
                Vector3 bo0 = new Vector3(ho0.x, -halfT, ho0.z);
                Vector3 bo1 = new Vector3(ho1.x, -halfT, ho1.z);
                mb.AddQuad(bi1, bi0, bo0, bo1);

                // Outer tooth perimeter & inner bore walls
                mb.AddQuad(ho0, ho1, bo1, bo0);
                mb.AddQuad(bi0, bi1, hi1, hi0);

                // Step wall between rootR and outerR at tooth edges
                float nextPhase = (i + 1) % 4;
                bool nextTip = nextPhase == 1 || nextPhase == 2;
                if (isTip != nextTip)
                {
                    float rMin = Mathf.Min(radB, nextTip ? outerR : rootR);
                    float rMax = Mathf.Max(radB, nextTip ? outerR : rootR);
                    Vector3 tn0 = new Vector3(Mathf.Cos(a1) * rMin, halfT, Mathf.Sin(a1) * rMin);
                    Vector3 tn1 = new Vector3(Mathf.Cos(a1) * rMax, halfT, Mathf.Sin(a1) * rMax);
                    Vector3 bn0 = new Vector3(tn0.x, -halfT, tn0.z);
                    Vector3 bn1 = new Vector3(tn1.x, -halfT, tn1.z);
                    if (!isTip && nextTip) mb.AddQuad(tn1, tn0, bn0, bn1);
                    else mb.AddQuad(tn0, tn1, bn1, bn0);
                }
            }

            return mb.ToMesh(name);
        }

        public static Mesh BuildTorusMesh(string name, int majorSegs, int minorSegs, float majorR, float minorR)
        {
            var mb = new MeshBuilder();
            for (int i = 0; i < majorSegs; i++)
            {
                float u0 = (i / (float)majorSegs) * Mathf.PI * 2f;
                float u1 = ((i + 1) / (float)majorSegs) * Mathf.PI * 2f;
                for (int j = 0; j < minorSegs; j++)
                {
                    float v0 = (j / (float)minorSegs) * Mathf.PI * 2f;
                    float v1 = ((j + 1) / (float)minorSegs) * Mathf.PI * 2f;

                    Vector3 p00 = TorusPoint(u0, v0, majorR, minorR);
                    Vector3 p10 = TorusPoint(u1, v0, majorR, minorR);
                    Vector3 p11 = TorusPoint(u1, v1, majorR, minorR);
                    Vector3 p01 = TorusPoint(u0, v1, majorR, minorR);
                    mb.AddQuad(p00, p01, p11, p10);
                }
            }
            return mb.ToMesh(name);
        }

        private static Vector3 TorusPoint(float u, float v, float majorR, float minorR)
        {
            float cosV = Mathf.Cos(v);
            float r = majorR + minorR * cosV;
            return new Vector3(Mathf.Cos(u) * r, Mathf.Sin(v) * minorR, Mathf.Sin(u) * r);
        }

        public static Mesh BuildLatheBottleMesh(string name)
        {
            // Clean tapered recycling bottle silhouette: flat base -> barrel -> shoulder -> neck -> collar cap
            Vector2[] profile =
            {
                new Vector2(0.068f, -0.14f),
                new Vector2(0.078f, -0.12f),
                new Vector2(0.078f,  0.02f),
                new Vector2(0.068f,  0.05f),
                new Vector2(0.032f,  0.10f),
                new Vector2(0.030f,  0.145f),
                new Vector2(0.038f,  0.155f),
                new Vector2(0.036f,  0.180f)
            };
            return BuildLathe(name, profile, 12);
        }

        public static Mesh BuildRibbedDrumMesh(string name)
        {
            // Industrial ribbed drum / crushed soda barrel with beaded hoops
            Vector2[] profile =
            {
                new Vector2(0.078f, -0.12f),
                new Vector2(0.088f, -0.11f),
                new Vector2(0.080f, -0.09f),
                new Vector2(0.080f, -0.035f),
                new Vector2(0.092f, -0.025f),
                new Vector2(0.080f, -0.015f),
                new Vector2(0.080f,  0.015f),
                new Vector2(0.092f,  0.025f),
                new Vector2(0.080f,  0.035f),
                new Vector2(0.080f,  0.09f),
                new Vector2(0.088f,  0.11f),
                new Vector2(0.078f,  0.12f)
            };
            return BuildLathe(name, profile, 12);
        }

        private static Mesh BuildLathe(string name, Vector2[] profile, int sides)
        {
            var mb = new MeshBuilder();
            for (int r = 0; r < profile.Length - 1; r++)
            {
                float r0 = profile[r].x;
                float y0 = profile[r].y;
                float r1 = profile[r + 1].x;
                float y1 = profile[r + 1].y;

                for (int s = 0; s < sides; s++)
                {
                    float a0 = (s / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;

                    Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                    Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                    Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                    Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                    mb.AddQuad(b1, b0, t0, t1);
                }
            }

            // Cap top and bottom cleanly
            float rb = profile[0].x;
            float yb = profile[0].y;
            float rt = profile[profile.Length - 1].x;
            float yt = profile[profile.Length - 1].y;
            Vector3 botCenter = new Vector3(0f, yb, 0f);
            Vector3 topCenter = new Vector3(0f, yt, 0f);
            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;
                mb.AddTri(botCenter, new Vector3(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb), new Vector3(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb));
                mb.AddTri(topCenter, new Vector3(Mathf.Cos(a1) * rt, yt, Mathf.Sin(a1) * rt), new Vector3(Mathf.Cos(a0) * rt, yt, Mathf.Sin(a0) * rt));
            }
            return mb.ToMesh(name);
        }

        public static Mesh BuildShardMesh(string name)
        {
            // Asymmetric faceted metal scrap shard/flake (NO square cube!)
            var mb = new MeshBuilder();
            Vector3 top = new Vector3(0.02f, 0.095f, 0.01f);
            Vector3 bot = new Vector3(-0.01f, -0.055f, -0.01f);
            Vector3[] ring =
            {
                new Vector3( 0.085f,  0.010f,  0.015f),
                new Vector3( 0.025f,  0.028f,  0.078f),
                new Vector3(-0.075f,  0.005f,  0.040f),
                new Vector3(-0.062f, -0.010f, -0.065f),
                new Vector3( 0.048f,  0.018f, -0.072f)
            };

            for (int i = 0; i < ring.Length; i++)
            {
                Vector3 p0 = ring[i];
                Vector3 p1 = ring[(i + 1) % ring.Length];
                mb.AddTri(top, p1, p0);
                mb.AddTri(bot, p0, p1);
            }
            return mb.ToMesh(name);
        }

        public static Mesh BuildFlaredPanMesh(string name)
        {
            // Shallow hexagonal-beveled open shredder tray (slanted bowl silhouette, NOT a flat box)
            return BuildLathe(name, new[]
            {
                new Vector2(0.14f, 0.00f),
                new Vector2(0.16f, 0.015f),
                new Vector2(0.21f, 0.065f),
                new Vector2(0.19f, 0.068f),
                new Vector2(0.14f, 0.022f)
            }, 8);
        }

        public static Mesh BuildTrapezoidIngotMesh(string name)
        {
            // Classic tapered trapezoid bullion ingot bar (flat wide base -> slanted flanks -> smaller top)
            var mb = new MeshBuilder();
            float bw = 0.085f, bl = 0.165f;
            float tw = 0.054f, tl = 0.125f, h = 0.095f;

            Vector3 b0 = new Vector3(-bw, 0f, -bl);
            Vector3 b1 = new Vector3( bw, 0f, -bl);
            Vector3 b2 = new Vector3( bw, 0f,  bl);
            Vector3 b3 = new Vector3(-bw, 0f,  bl);

            Vector3 t0 = new Vector3(-tw, h, -tl);
            Vector3 t1 = new Vector3( tw, h, -tl);
            Vector3 t2 = new Vector3( tw, h,  tl);
            Vector3 t3 = new Vector3(-tw, h,  tl);

            mb.AddQuad(b0, b3, b2, b1); // bottom
            mb.AddQuad(t0, t1, t2, t3); // top
            mb.AddQuad(b0, b1, t1, t0); // front
            mb.AddQuad(b1, b2, t2, t1); // right
            mb.AddQuad(b2, b3, t3, t2); // back
            mb.AddQuad(b3, b0, t0, t3); // left
            return mb.ToMesh(name);
        }

        public static Mesh BuildHexPrismMesh(string name, float radius, float height)
        {
            var mb = new MeshBuilder();
            return BuildLathe(name, new[]
            {
                new Vector2(radius * 0.85f, 0f),
                new Vector2(radius, height * 0.2f),
                new Vector2(radius, height * 0.8f),
                new Vector2(radius * 0.85f, height)
            }, 6);
        }
    }
}
