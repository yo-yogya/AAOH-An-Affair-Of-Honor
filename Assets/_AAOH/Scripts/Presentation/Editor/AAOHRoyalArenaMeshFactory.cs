using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AAOH.Presentation.Editor
{
    /// <summary>
    /// Procedural 3D architectural mesh generator crafting royal AAOH arena geometry:
    /// beveled colosseum tiers, curved Roman & Gothic arches, fluted classical columns,
    /// faceted crystal clusters, jagged monoliths, ornate balustrades, wrought-iron spears,
    /// tessellated water/lava rings, aurora/banner strips, gnarled roots, and sky domes.
    /// Zero Collider components are ever attached to keep AR hitbox raycasts clean.
    /// </summary>
    public static class AAOHRoyalArenaMeshFactory
    {
        public static Mesh SaveOrUpdateMeshAsset(string meshPath, Mesh built)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, meshPath);
                return built;
            }

            existing.Clear();
            existing.SetVertices(built.vertices);
            existing.SetNormals(built.normals);
            existing.SetUVs(0, built.uv);
            existing.SetTriangles(built.triangles, 0);
            existing.RecalculateBounds();
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        public static Mesh BuildFloorDiscMesh(float radius, float skirtDepth, int segments)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Center vertex with exact planar circular UV (0.5, 0.5)
            verts.Add(new Vector3(0f, 0.002f, 0f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            // Concentric inner ring for crisp lighting interpolation + outer beveled ring
            float[] ringFactors = { 0.5f, 0.96f, 1.0f };
            float[] ringHeights = { 0.002f, 0.002f, -0.012f };

            int ringStart = verts.Count;
            for (int r = 0; r < ringFactors.Length; r++)
            {
                float rad = radius * ringFactors[r];
                float y = ringHeights[r];
                for (int s = 0; s <= segments; s++)
                {
                    float a = (s / (float)segments) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    verts.Add(new Vector3(ca * rad, y, sa * rad));
                    norms.Add(r == 2 ? new Vector3(ca * 0.35f, 0.93f, sa * 0.35f).normalized : Vector3.up);
                    uvs.Add(new Vector2(0.5f + 0.5f * ca * ringFactors[r], 0.5f + 0.5f * sa * ringFactors[r]));
                }
            }

            int stride = segments + 1;
            // Center fan to ring 0 (CCW looking down from +Y => normal +Y)
            for (int s = 0; s < segments; s++)
            {
                tris.Add(0);
                tris.Add(ringStart + s + 1);
                tris.Add(ringStart + s);
            }

            // Ring strips
            for (int r = 0; r < ringFactors.Length - 1; r++)
            {
                int r0 = ringStart + r * stride;
                int r1 = ringStart + (r + 1) * stride;
                for (int s = 0; s < segments; s++)
                {
                    tris.Add(r0 + s);
                    tris.Add(r0 + s + 1);
                    tris.Add(r1 + s);

                    tris.Add(r0 + s + 1);
                    tris.Add(r1 + s + 1);
                    tris.Add(r1 + s);
                }
            }

            // Outer vertical skirt
            int skirtTop = verts.Count;
            for (int s = 0; s <= segments; s++)
            {
                float a = (s / (float)segments) * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                Vector3 nOut = new Vector3(ca, 0f, sa);
                verts.Add(new Vector3(ca * radius, -0.012f, sa * radius));
                norms.Add(nOut);
                uvs.Add(new Vector2(s / (float)segments, 1f));

                verts.Add(new Vector3(ca * radius, -skirtDepth, sa * radius));
                norms.Add(nOut);
                uvs.Add(new Vector2(s / (float)segments, 0f));
            }

            for (int s = 0; s < segments; s++)
            {
                int c0 = skirtTop + s * 2;
                int c1 = c0 + 2;
                tris.Add(c0);
                tris.Add(c1);
                tris.Add(c0 + 1);

                tris.Add(c0 + 1);
                tris.Add(c1);
                tris.Add(c1 + 1);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildLatheMesh(Vector2[] ccwProfile, int angularSegments, bool flatFacets)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float dTheta = (Mathf.PI * 2f) / angularSegments;
            int n = ccwProfile.Length;

            for (int k = 0; k < n; k++)
            {
                Vector2 p0 = ccwProfile[k];
                Vector2 p1 = ccwProfile[(k + 1) % n];
                Vector2 edge = p1 - p0;
                if (edge.sqrMagnitude < 1e-8f) continue;

                Vector2 outProfileNorm = new Vector2(edge.y, -edge.x).normalized;
                float v0 = (float)k / n;
                float v1 = (float)(k + 1) / n;

                if (flatFacets)
                {
                    for (int s = 0; s < angularSegments; s++)
                    {
                        float t0 = s * dTheta;
                        float t1 = (s + 1) * dTheta;
                        float tMid = (t0 + t1) * 0.5f;
                        Vector3 facetNorm = new Vector3(Mathf.Cos(tMid) * outProfileNorm.x, outProfileNorm.y, Mathf.Sin(tMid) * outProfileNorm.x).normalized;

                        float c0 = Mathf.Cos(t0), s0 = Mathf.Sin(t0);
                        float c1 = Mathf.Cos(t1), s1 = Mathf.Sin(t1);
                        int baseIdx = verts.Count;
                        verts.Add(new Vector3(p0.x * c0, p0.y, p0.x * s0)); norms.Add(facetNorm); uvs.Add(new Vector2((float)s / angularSegments, v0));
                        verts.Add(new Vector3(p1.x * c0, p1.y, p1.x * s0)); norms.Add(facetNorm); uvs.Add(new Vector2((float)s / angularSegments, v1));
                        verts.Add(new Vector3(p0.x * c1, p0.y, p0.x * s1)); norms.Add(facetNorm); uvs.Add(new Vector2((float)(s + 1) / angularSegments, v0));
                        verts.Add(new Vector3(p1.x * c1, p1.y, p1.x * s1)); norms.Add(facetNorm); uvs.Add(new Vector2((float)(s + 1) / angularSegments, v1));

                        if (p0.x > 0.0001f) { tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2); }
                        if (p1.x > 0.0001f) { tris.Add(baseIdx + 1); tris.Add(baseIdx + 3); tris.Add(baseIdx + 2); }
                    }
                }
                else
                {
                    int ringStart = verts.Count;
                    for (int s = 0; s <= angularSegments; s++)
                    {
                        float t = s * dTheta;
                        float ct = Mathf.Cos(t), st = Mathf.Sin(t);
                        float u = (float)s / angularSegments;
                        Vector3 ringNorm = new Vector3(ct * outProfileNorm.x, outProfileNorm.y, st * outProfileNorm.x).normalized;
                        verts.Add(new Vector3(p0.x * ct, p0.y, p0.x * st)); norms.Add(ringNorm); uvs.Add(new Vector2(u, v0));
                        verts.Add(new Vector3(p1.x * ct, p1.y, p1.x * st)); norms.Add(ringNorm); uvs.Add(new Vector2(u, v1));
                    }

                    for (int s = 0; s < angularSegments; s++)
                    {
                        int col0 = ringStart + s * 2;
                        int col1 = col0 + 2;
                        if (p0.x > 0.0001f) { tris.Add(col0); tris.Add(col0 + 1); tris.Add(col1); }
                        if (p1.x > 0.0001f) { tris.Add(col0 + 1); tris.Add(col1 + 1); tris.Add(col1); }
                    }
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildFlutedRoyalColumnMesh(float baseRadius, float height, int sides = 12)
        {
            // Grounded deep plinth + fluted tapered shaft + stepped ornate capital
            var profile = new List<Vector2>
            {
                new Vector2(0f, -0.25f),
                new Vector2(baseRadius * 1.48f, -0.25f),
                new Vector2(baseRadius * 1.48f, 0.09f),
                new Vector2(baseRadius * 1.24f, 0.14f),
                new Vector2(baseRadius * 1.04f, 0.21f),
                new Vector2(baseRadius * 0.86f, height * 0.78f),
                new Vector2(baseRadius * 1.06f, height * 0.85f),
                new Vector2(baseRadius * 1.38f, height * 0.92f),
                new Vector2(baseRadius * 1.44f, height),
                new Vector2(0f, height)
            };
            return BuildLatheMesh(profile.ToArray(), sides, flatFacets: true);
        }

        public static Mesh BuildRomanArchMesh(float halfSpan, float height, float depth, float postThickness, bool brokenRightCrown)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float springY = height * 0.56f;
            float innerR = Mathf.Max(0.18f, halfSpan - postThickness);
            float outerR = halfSpan + postThickness * 0.35f;

            // Grounded column piers extending -0.35m below y=0 so arches sit solidly even over outer water/lava moats
            const float pierBaseY = -0.35f;
            float leftPostH = springY - pierBaseY;
            float rightPostTop = brokenRightCrown ? springY * 0.92f : springY;
            float rightPostH = rightPostTop - pierBaseY;
            AppendBox(verts, norms, uvs, tris, new Vector3(-halfSpan, (springY + pierBaseY) * 0.5f, 0f), new Vector3(postThickness, leftPostH, depth));
            AppendBox(verts, norms, uvs, tris, new Vector3(-halfSpan, 0.02f, 0f), new Vector3(postThickness * 1.32f, 0.16f, depth * 1.28f));
            AppendBox(verts, norms, uvs, tris, new Vector3(-halfSpan, springY - 0.04f, 0f), new Vector3(postThickness * 1.28f, 0.09f, depth * 1.22f));

            AppendBox(verts, norms, uvs, tris, new Vector3(halfSpan, (rightPostTop + pierBaseY) * 0.5f, 0f), new Vector3(postThickness, rightPostH, depth));
            AppendBox(verts, norms, uvs, tris, new Vector3(halfSpan, 0.02f, 0f), new Vector3(postThickness * 1.32f, 0.16f, depth * 1.28f));
            if (!brokenRightCrown)
            {
                AppendBox(verts, norms, uvs, tris, new Vector3(halfSpan, springY - 0.04f, 0f), new Vector3(postThickness * 1.28f, 0.09f, depth * 1.22f));
            }

            // Curved keystone arch voussoirs (leaving open center break if brokenRightCrown)
            int archSegs = 12;
            float maxDeg = brokenRightCrown ? 112f : 180f;
            for (int i = 0; i < archSegs; i++)
            {
                float a0 = Mathf.Deg2Rad * Mathf.Lerp(180f, 180f - maxDeg, i / (float)archSegs);
                float a1 = Mathf.Deg2Rad * Mathf.Lerp(180f, 180f - maxDeg, (i + 1) / (float)archSegs);
                if (brokenRightCrown && i >= 7)
                {
                    continue;
                }

                float rMidIn = innerR;
                float rMidOut = (i == 5 || i == 6) ? outerR * 1.07f : outerR; // Keystone highlight
                Vector3 pIn0 = new Vector3(Mathf.Cos(a0) * rMidIn, springY + Mathf.Sin(a0) * rMidIn, 0f);
                Vector3 pOut0 = new Vector3(Mathf.Cos(a0) * rMidOut, springY + Mathf.Sin(a0) * rMidOut, 0f);
                Vector3 pIn1 = new Vector3(Mathf.Cos(a1) * rMidIn, springY + Mathf.Sin(a1) * rMidIn, 0f);
                Vector3 pOut1 = new Vector3(Mathf.Cos(a1) * rMidOut, springY + Mathf.Sin(a1) * rMidOut, 0f);
                AppendExtrudedQuadPrism(verts, norms, uvs, tris, pIn0, pOut0, pOut1, pIn1, depth);
            }

            if (!brokenRightCrown)
            {
                // Royal flat entablature cornice lintel crowning the top of the arch
                float topY = springY + outerR + 0.06f;
                AppendBox(verts, norms, uvs, tris, new Vector3(0f, topY, 0f), new Vector3(halfSpan * 2f + postThickness * 1.4f, 0.11f, depth * 1.25f));
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildGothicPointedArchMesh(float halfSpan, float height, float depth, float postThickness, bool brokenRight)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float springY = height * 0.48f;
            const float pierBaseY = -0.35f;
            AppendBox(verts, norms, uvs, tris, new Vector3(-halfSpan, (springY + pierBaseY) * 0.5f, 0f), new Vector3(postThickness, springY - pierBaseY, depth));
            AppendBox(verts, norms, uvs, tris, new Vector3(-halfSpan, 0.02f, 0f), new Vector3(postThickness * 1.35f, 0.18f, depth * 1.3f));

            float rightTop = brokenRight ? springY * 0.78f : springY;
            AppendBox(verts, norms, uvs, tris, new Vector3(halfSpan, (rightTop + pierBaseY) * 0.5f, 0f), new Vector3(postThickness, rightTop - pierBaseY, depth));
            AppendBox(verts, norms, uvs, tris, new Vector3(halfSpan, 0.02f, 0f), new Vector3(postThickness * 1.35f, 0.18f, depth * 1.3f));

            // Pointed gothic curved ribs meeting at tall apex
            float apexY = height;
            int steps = 7;
            for (int side = 0; side < 2; side++)
            {
                if (brokenRight && side == 1) continue;
                float dirX = side == 0 ? -1f : 1f;
                for (int i = 0; i < steps; i++)
                {
                    float t0 = i / (float)steps;
                    float t1 = (i + 1) / (float)steps;
                    float x0 = dirX * Mathf.Lerp(halfSpan, 0f, Mathf.Pow(t0, 0.78f));
                    float y0 = Mathf.Lerp(springY, apexY, Mathf.Sin(t0 * Mathf.PI * 0.5f));
                    float x1 = dirX * Mathf.Lerp(halfSpan, 0f, Mathf.Pow(t1, 0.78f));
                    float y1 = Mathf.Lerp(springY, apexY, Mathf.Sin(t1 * Mathf.PI * 0.5f));

                    Vector3 d = new Vector3(x1 - x0, y1 - y0, 0f).normalized;
                    Vector3 nOut = new Vector3(-d.y * dirX, d.x * dirX, 0f).normalized * (postThickness * 0.92f);
                    Vector3 p0In = new Vector3(x0, y0, 0f) - nOut * 0.5f;
                    Vector3 p0Out = new Vector3(x0, y0, 0f) + nOut * 0.5f;
                    Vector3 p1In = new Vector3(x1, y1, 0f) - nOut * 0.5f;
                    Vector3 p1Out = new Vector3(x1, y1, 0f) + nOut * 0.5f;
                    if (side == 0)
                        AppendExtrudedQuadPrism(verts, norms, uvs, tris, p0In, p0Out, p1Out, p1In, depth);
                    else
                        AppendExtrudedQuadPrism(verts, norms, uvs, tris, p1In, p1Out, p0Out, p0In, depth);
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildCurvedTieredArcMesh(float startDeg, float endDeg, float innerRadius, float stepWidth, float stepHeight, int tiers, int arcSegments)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float rad0 = startDeg * Mathf.Deg2Rad;
            float rad1 = endDeg * Mathf.Deg2Rad;

            for (int t = 0; t < tiers; t++)
            {
                float rIn = innerRadius + t * stepWidth * 0.72f;
                float rOut = rIn + stepWidth;
                float yBot = -0.22f;
                float yTop = (t + 1) * stepHeight;

                for (int s = 0; s < arcSegments; s++)
                {
                    float a0 = Mathf.Lerp(rad0, rad1, s / (float)arcSegments);
                    float a1 = Mathf.Lerp(rad0, rad1, (s + 1) / (float)arcSegments);
                    float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                    float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                    // Top face
                    AddFlatQuad(verts, norms, uvs, tris,
                        new Vector3(c0 * rIn, yTop, s0 * rIn),
                        new Vector3(c0 * rOut, yTop, s0 * rOut),
                        new Vector3(c1 * rOut, yTop, s1 * rOut),
                        new Vector3(c1 * rIn, yTop, s1 * rIn),
                        Vector3.up);

                    // Inner vertical step riser
                    Vector3 nIn = new Vector3(-(c0 + c1) * 0.5f, 0f, -(s0 + s1) * 0.5f).normalized;
                    AddFlatQuad(verts, norms, uvs, tris,
                        new Vector3(c1 * rIn, yBot, s1 * rIn),
                        new Vector3(c1 * rIn, yTop, s1 * rIn),
                        new Vector3(c0 * rIn, yTop, s0 * rIn),
                        new Vector3(c0 * rIn, yBot, s0 * rIn),
                        nIn);

                    // Outer back wall
                    Vector3 nOut = -nIn;
                    AddFlatQuad(verts, norms, uvs, tris,
                        new Vector3(c0 * rOut, yBot, s0 * rOut),
                        new Vector3(c0 * rOut, yTop, s0 * rOut),
                        new Vector3(c1 * rOut, yTop, s1 * rOut),
                        new Vector3(c1 * rOut, yBot, s1 * rOut),
                        nOut);
                }

                // End caps
                Vector3 capStartDir = new Vector3(Mathf.Sin(rad0), 0f, -Mathf.Cos(rad0)).normalized;
                AddFlatQuad(verts, norms, uvs, tris,
                    new Vector3(Mathf.Cos(rad0) * rIn, yBot, Mathf.Sin(rad0) * rIn),
                    new Vector3(Mathf.Cos(rad0) * rIn, yTop, Mathf.Sin(rad0) * rIn),
                    new Vector3(Mathf.Cos(rad0) * rOut, yTop, Mathf.Sin(rad0) * rOut),
                    new Vector3(Mathf.Cos(rad0) * rOut, yBot, Mathf.Sin(rad0) * rOut),
                    capStartDir);

                Vector3 capEndDir = new Vector3(-Mathf.Sin(rad1), 0f, Mathf.Cos(rad1)).normalized;
                AddFlatQuad(verts, norms, uvs, tris,
                    new Vector3(Mathf.Cos(rad1) * rOut, yBot, Mathf.Sin(rad1) * rOut),
                    new Vector3(Mathf.Cos(rad1) * rOut, yTop, Mathf.Sin(rad1) * rOut),
                    new Vector3(Mathf.Cos(rad1) * rIn, yTop, Mathf.Sin(rad1) * rIn),
                    new Vector3(Mathf.Cos(rad1) * rIn, yBot, Mathf.Sin(rad1) * rIn),
                    capEndDir);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildBalustradeArcMesh(float startDeg, float endDeg, float radius, float height, int postCount, bool gothicIronSpikes = false)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float rad0 = startDeg * Mathf.Deg2Rad;
            float rad1 = endDeg * Mathf.Deg2Rad;
            int segs = Mathf.Max(8, postCount * 2);

            // Base stone/iron rail & top rail
            float railThick = gothicIronSpikes ? 0.028f : 0.06f;
            float railWidth = gothicIronSpikes ? 0.045f : 0.11f;
            AppendArcRail(verts, norms, uvs, tris, rad0, rad1, radius, 0.04f, railWidth, railThick * 1.4f, segs);
            if (!gothicIronSpikes)
            {
                AppendArcRail(verts, norms, uvs, tris, rad0, rad1, radius, height, railWidth * 1.25f, railThick * 1.5f, segs);
            }
            else
            {
                AppendArcRail(verts, norms, uvs, tris, rad0, rad1, radius, height * 0.72f, railWidth * 0.9f, railThick, segs);
            }

            // Vertical balusters or pointed wrought-iron spears
            for (int p = 0; p <= postCount; p++)
            {
                float a = Mathf.Lerp(rad0, rad1, p / (float)postCount);
                Vector3 pos = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                float postW = gothicIronSpikes ? 0.026f : 0.055f;
                if (gothicIronSpikes)
                {
                    AppendTaperedPrism(verts, norms, uvs, tris, pos, 0.02f, height * 0.85f, postW, postW * 0.85f, 4);
                    AppendTaperedPrism(verts, norms, uvs, tris, pos, height * 0.85f, height * 1.12f, postW * 1.4f, 0.002f, 4);
                }
                else
                {
                    AppendTaperedPrism(verts, norms, uvs, tris, pos, 0.05f, height * 0.5f, postW * 0.9f, postW * 1.15f, 6);
                    AppendTaperedPrism(verts, norms, uvs, tris, pos, height * 0.5f, height - 0.03f, postW * 1.15f, postW * 0.82f, 6);
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildJaggedMonolithMesh(float baseRadius, float height, int sides, int seed, float tipOffsetX = 0.08f, float tipOffsetZ = 0.04f)
        {
            var rng = new System.Random(seed);
            int rings = 5;
            var ringPts = new Vector3[rings][];
            float[] heights = { 0f, height * 0.25f, height * 0.56f, height * 0.82f, height };
            float[] radScales = { 1.12f, 0.95f, 0.76f, 0.48f, 0.03f };

            for (int r = 0; r < rings; r++)
            {
                ringPts[r] = new Vector3[sides];
                float frac = r / (float)(rings - 1);
                Vector3 centerOff = new Vector3(tipOffsetX * frac * frac, heights[r], tipOffsetZ * frac * frac);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    float jitter = r == rings - 1 ? 1f : (0.78f + (float)rng.NextDouble() * 0.44f);
                    float rad = baseRadius * radScales[r] * jitter;
                    ringPts[r][s] = centerOff + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                }
            }

            return BuildFacetedRingStackMesh(ringPts, sides);
        }

        public static Mesh BuildFacetedCrystalClusterMesh(float baseRadius, float mainHeight, int branchCount, int seed)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var rng = new System.Random(seed);

            // Central hero spire
            AppendCrystalPrism(verts, norms, uvs, tris, Vector3.zero, Quaternion.Euler(-4f, 12f, 3f), baseRadius, mainHeight, 6);

            // Surrounding dynamic crystalline shards jutting outward
            for (int i = 0; i < branchCount; i++)
            {
                float a = (i / (float)branchCount) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.45);
                float h = mainHeight * (0.38f + (float)rng.NextDouble() * 0.36f);
                float r = baseRadius * (0.45f + (float)rng.NextDouble() * 0.28f);
                float tilt = 18f + (float)rng.NextDouble() * 22f;
                Vector3 offset = new Vector3(Mathf.Cos(a) * baseRadius * 0.75f, 0f, Mathf.Sin(a) * baseRadius * 0.75f);
                Quaternion rot = Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.up) * Quaternion.Euler(0f, 0f, -tilt);
                AppendCrystalPrism(verts, norms, uvs, tris, offset, rot, r, h, 5);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildStormPylonMesh(float height, float baseRadius)
        {
            var profile = new[]
            {
                new Vector2(0f, -0.25f),
                new Vector2(baseRadius * 1.45f, -0.25f),
                new Vector2(baseRadius * 1.35f, 0.14f),
                new Vector2(baseRadius * 1.05f, 0.24f),
                new Vector2(baseRadius * 0.82f, height * 0.54f),
                new Vector2(baseRadius * 1.12f, height * 0.60f),
                new Vector2(baseRadius * 0.72f, height * 0.65f),
                new Vector2(baseRadius * 0.56f, height * 0.84f),
                new Vector2(baseRadius * 0.88f, height * 0.89f),
                new Vector2(baseRadius * 0.48f, height * 0.94f),
                new Vector2(baseRadius * 0.08f, height),
                new Vector2(0f, height)
            };
            return BuildLatheMesh(profile, 8, flatFacets: true);
        }

        public static Mesh BuildGimbalRingMesh(float radius, float radialWidth, float thickness, int segments = 48)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float rIn = radius - radialWidth * 0.5f;
            float rOut = radius + radialWidth * 0.5f;
            float h2 = thickness * 0.5f;

            for (int s = 0; s < segments; s++)
            {
                float a0 = (s / (float)segments) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)segments) * Mathf.PI * 2f;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c0 * rIn, h2, s0 * rIn), new Vector3(c0 * rOut, h2, s0 * rOut), new Vector3(c1 * rOut, h2, s1 * rOut), new Vector3(c1 * rIn, h2, s1 * rIn), Vector3.up);
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c1 * rIn, -h2, s1 * rIn), new Vector3(c1 * rOut, -h2, s1 * rOut), new Vector3(c0 * rOut, -h2, s0 * rOut), new Vector3(c0 * rIn, -h2, s0 * rIn), Vector3.down);

                Vector3 nOut = new Vector3((c0 + c1) * 0.5f, 0f, (s0 + s1) * 0.5f).normalized;
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c0 * rOut, -h2, s0 * rOut), new Vector3(c0 * rOut, h2, s0 * rOut), new Vector3(c1 * rOut, h2, s1 * rOut), new Vector3(c1 * rOut, -h2, s1 * rOut), nOut);
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c1 * rIn, -h2, s1 * rIn), new Vector3(c1 * rIn, h2, s1 * rIn), new Vector3(c0 * rIn, h2, s0 * rIn), new Vector3(c0 * rIn, -h2, s0 * rIn), -nOut);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildOuterWaterRingMesh(float innerRadius, float outerRadius, float yHeight, int segTheta = 48, int segRadial = 4)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = segTheta + 1;
            for (int r = 0; r <= segRadial; r++)
            {
                float rf = r / (float)segRadial;
                float rad = Mathf.Lerp(innerRadius, outerRadius, rf);
                for (int s = 0; s <= segTheta; s++)
                {
                    float af = s / (float)segTheta;
                    float a = af * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, yHeight, Mathf.Sin(a) * rad));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(af * 3f, rf));
                }
            }

            for (int r = 0; r < segRadial; r++)
            {
                for (int s = 0; s < segTheta; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + stride;
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i1);
                    tris.Add(i0 + 1); tris.Add(i1 + 1); tris.Add(i1);
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildFlowStripMesh(float width, float height, float arcBend, int segX = 12, int segY = 12, bool pointedBottom = false)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = segX + 1;
            for (int y = 0; y <= segY; y++)
            {
                float v = y / (float)segY;
                float py = (v - 0.5f) * height;
                for (int x = 0; x <= segX; x++)
                {
                    float u = x / (float)segX;
                    float centered = (u - 0.5f);
                    float px = centered * width;
                    if (pointedBottom)
                    {
                        // Royal swallowtail / heraldic pennant point along bottom edge (v near 0)
                        float pointPull = (1f - Mathf.Clamp01(v * 2.2f)) * (1f - Mathf.Abs(centered) * 2f) * (height * 0.18f);
                        py -= pointPull;
                    }
                    float pz = -Mathf.Cos(centered * Mathf.PI) * arcBend + arcBend;
                    verts.Add(new Vector3(px, py, pz));
                    norms.Add(Vector3.back);
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int y = 0; y < segY; y++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int i0 = y * stride + x;
                    int i1 = i0 + stride;
                    tris.Add(i0); tris.Add(i1); tris.Add(i0 + 1);
                    tris.Add(i0 + 1); tris.Add(i1); tris.Add(i1 + 1);
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildGnarledRootMesh(float length, float baseRadius, int steps = 10, int radialSides = 6, int seed = 5)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            var rings = new Vector3[steps + 1][];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float r = baseRadius * Mathf.Lerp(1f, 0.14f, t);
                Vector3 center = new Vector3(
                    Mathf.Sin(t * Mathf.PI * 1.4f + seed) * 0.14f * length,
                    Mathf.Sin(t * Mathf.PI) * 0.22f * length,
                    t * length);
                rings[i] = new Vector3[radialSides];
                for (int s = 0; s < radialSides; s++)
                {
                    float a = (s / (float)radialSides) * Mathf.PI * 2f + t * 1.5f;
                    rings[i][s] = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                }
            }

            return BuildFacetedRingStackMesh(rings, radialSides);
        }

        public static Mesh BuildMushroomClusterMesh(float scale)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3[] offsets = { Vector3.zero, new Vector3(0.085f, 0f, 0.045f), new Vector3(-0.075f, 0f, 0.06f) };
            float[] heights = { 0.24f, 0.16f, 0.12f };
            float[] capRads = { 0.095f, 0.065f, 0.052f };

            for (int m = 0; m < 3; m++)
            {
                float h = heights[m] * scale;
                float r = capRads[m] * scale;
                AppendTaperedPrism(verts, norms, uvs, tris, offsets[m], 0f, h * 0.72f, r * 0.30f, r * 0.22f, 6);
                AppendTaperedPrism(verts, norms, uvs, tris, offsets[m], h * 0.70f, h * 0.90f, r * 1.05f, r * 0.65f, 8);
                AppendTaperedPrism(verts, norms, uvs, tris, offsets[m], h * 0.90f, h * 1.02f, r * 0.65f, 0.004f, 8);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildSkySphereMesh(float radius, int lonSegs = 24, int latSegs = 14)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = lonSegs + 1;
            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = lat / (float)latSegs;
                float phi = Mathf.Lerp(-Mathf.PI * 0.32f, Mathf.PI * 0.5f, v);
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = lon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(cp * Mathf.Cos(theta), sp, cp * Mathf.Sin(theta));
                    verts.Add(dir * radius);
                    norms.Add(-dir);
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int i0 = lat * stride + lon;
                    int i1 = i0 + stride;
                    tris.Add(i0); tris.Add(i1); tris.Add(i0 + 1);
                    tris.Add(i0 + 1); tris.Add(i1); tris.Add(i1 + 1);
                }
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildBattleSpikeCrownMesh(float startDeg, float endDeg, float radius, float spikeHeight, int spikeCount, float inwardLeanDeg = 14f)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float rad0 = startDeg * Mathf.Deg2Rad;
            float rad1 = endDeg * Mathf.Deg2Rad;
            AppendArcRail(verts, norms, uvs, tris, rad0, rad1, radius, -0.06f, 0.22f, 0.28f, Mathf.Max(10, spikeCount * 2));

            for (int i = 0; i <= spikeCount; i++)
            {
                float frac = spikeCount > 0 ? i / (float)spikeCount : 0.5f;
                float a = Mathf.Lerp(rad0, rad1, frac);
                Vector3 pos = new Vector3(Mathf.Cos(a) * radius, 0.04f, Mathf.Sin(a) * radius);
                Vector3 inward = new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a));
                Quaternion rot = Quaternion.LookRotation(inward, Vector3.up) * Quaternion.Euler(inwardLeanDeg, 0f, 0f);
                float h = spikeHeight * ((i % 2 == 0) ? 1.0f : 0.72f);
                AppendCrystalPrism(verts, norms, uvs, tris, pos, rot, 0.075f, h, 4);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildGiantBattleBladeMesh(float height, float width, float thickness)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float gripBottom = -0.30f;
            float guardY = height * 0.22f;
            float tipBaseY = height * 0.84f;

            // Hilt pommel & grip rooted firmly below y=0
            AppendTaperedPrism(verts, norms, uvs, tris, Vector3.zero, gripBottom, guardY, thickness * 0.45f, thickness * 0.48f, 6);
            // Fierce winged crossguard
            AppendBox(verts, norms, uvs, tris, new Vector3(0f, guardY, 0f), new Vector3(width * 2.5f, 0.11f, thickness * 1.45f));
            AppendCrystalPrism(verts, norms, uvs, tris, new Vector3(-width * 1.25f, guardY, 0f), Quaternion.Euler(0f, 0f, 52f), 0.055f, width * 0.9f, 4);
            AppendCrystalPrism(verts, norms, uvs, tris, new Vector3(width * 1.25f, guardY, 0f), Quaternion.Euler(0f, 0f, -52f), 0.055f, width * 0.9f, 4);

            // Diamond bevel sword blade rising cleanly to lethal apex
            Vector3 pL0 = new Vector3(-width * 0.56f, guardY + 0.05f, 0f);
            Vector3 pR0 = new Vector3(width * 0.56f, guardY + 0.05f, 0f);
            Vector3 pL1 = new Vector3(-width * 0.40f, tipBaseY, 0f);
            Vector3 pR1 = new Vector3(width * 0.40f, tipBaseY, 0f);
            Vector3 f0 = new Vector3(0f, guardY + 0.05f, -thickness * 0.55f);
            Vector3 f1 = new Vector3(0f, tipBaseY, -thickness * 0.42f);
            Vector3 b0 = new Vector3(0f, guardY + 0.05f, thickness * 0.55f);
            Vector3 b1 = new Vector3(0f, tipBaseY, thickness * 0.42f);
            Vector3 apex = new Vector3(0f, height, 0f);

            AddFlatQuad(verts, norms, uvs, tris, pL0, pL1, f1, f0, Vector3.Cross(pL1 - pL0, f0 - pL0).normalized);
            AddFlatQuad(verts, norms, uvs, tris, f0, f1, pR1, pR0, Vector3.Cross(f1 - f0, pR0 - f0).normalized);
            AddFlatQuad(verts, norms, uvs, tris, pR0, pR1, b1, b0, Vector3.Cross(pR1 - pR0, b0 - pR0).normalized);
            AddFlatQuad(verts, norms, uvs, tris, b0, b1, pL1, pL0, Vector3.Cross(b1 - b0, pL0 - b0).normalized);

            AddFlatTriangle(verts, norms, uvs, tris, pL1, apex, f1, Vector3.Cross(apex - pL1, f1 - pL1).normalized);
            AddFlatTriangle(verts, norms, uvs, tris, f1, apex, pR1, Vector3.Cross(apex - f1, pR1 - f1).normalized);
            AddFlatTriangle(verts, norms, uvs, tris, pR1, apex, b1, Vector3.Cross(apex - pR1, b1 - pR1).normalized);
            AddFlatTriangle(verts, norms, uvs, tris, b1, apex, pL1, Vector3.Cross(apex - b1, pL1 - b1).normalized);

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildTitanHornMesh(float baseRadius, float height, int steps = 10, int sides = 6, float curveX = 0.55f)
        {
            var rings = new Vector3[steps + 1][];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float y = Mathf.Lerp(-0.32f, height, t);
                float r = baseRadius * Mathf.Pow(1f - t * 0.94f, 0.85f);
                // Dramatic S-swept horn curve toward +X then hooking back sharply near tip
                float offsetX = (Mathf.Sin(t * Mathf.PI * 0.85f) * curveX) - (t * t * curveX * 0.35f);
                float offsetZ = Mathf.Sin(t * Mathf.PI) * 0.14f;
                Vector3 center = new Vector3(offsetX, y, offsetZ);
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f + t * 0.9f;
                    float ridge = (s % 2 == 0) ? 1.15f : 0.88f;
                    rings[i][s] = center + new Vector3(Mathf.Cos(a) * r * ridge, 0f, Mathf.Sin(a) * r * ridge);
                }
            }

            return BuildFacetedRingStackMesh(rings, sides);
        }

        public static Mesh BuildFlamePlumeMesh(float radius, float height)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Central roaring tongue + 3 twisted outer tongues
            AppendCrystalPrism(verts, norms, uvs, tris, new Vector3(0f, -0.02f, 0f), Quaternion.Euler(4f, 0f, -3f), radius, height, 5);
            for (int t = 0; t < 3; t++)
            {
                float a = t * 120f;
                float rad = Mathf.Deg2Rad * a;
                Vector3 off = new Vector3(Mathf.Cos(rad) * radius * 0.42f, 0f, Mathf.Sin(rad) * radius * 0.42f);
                Quaternion rot = Quaternion.Euler(14f, a + 20f, -12f);
                AppendCrystalPrism(verts, norms, uvs, tris, off, rot, radius * 0.65f, height * 0.78f, 4);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildVortexDiscMesh(float radius, int segments = 40)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            verts.Add(Vector3.zero);
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int s = 0; s <= segments; s++)
            {
                float a = (s / (float)segments) * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                verts.Add(new Vector3(ca * radius, 0f, sa * radius));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f + 0.5f * ca, 0.5f + 0.5f * sa));
            }

            for (int s = 0; s < segments; s++)
            {
                tris.Add(0);
                tris.Add(1 + s + 1);
                tris.Add(1 + s);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        public static Mesh BuildFloatingRockIslandMesh(float radius, float cragDepth, int seed)
        {
            var rng = new System.Random(seed);
            const int sides = 7;
            float[] heights = { -cragDepth, -cragDepth * 0.52f, -0.08f, 0.04f };
            float[] rads = { radius * 0.06f, radius * 0.48f, radius * 1.0f, radius * 0.92f };
            var ringPts = new Vector3[4][];
            for (int r = 0; r < 4; r++)
            {
                ringPts[r] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f + (r == 1 ? 0.22f : 0f);
                    float jit = r == 0 ? 1f : (0.78f + (float)rng.NextDouble() * 0.44f);
                    ringPts[r][s] = new Vector3(Mathf.Cos(a) * rads[r] * jit, heights[r], Mathf.Sin(a) * rads[r] * jit);
                }
            }
            return BuildFacetedRingStackMesh(ringPts, sides);
        }

        public static Mesh BuildChainLinkArcMesh(float halfSpan, float sagDepth, float linkThickness, int linkCount = 9)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float span = halfSpan * 2f;
            float segLen = span / linkCount;
            for (int i = 0; i < linkCount; i++)
            {
                float tMid = (i + 0.5f) / linkCount;
                float uMid = tMid * 2f - 1f;
                float yMid = -sagDepth * (1f - uMid * uMid);
                Vector3 center = new Vector3(uMid * halfSpan, yMid, 0f);
                bool verticalLink = (i % 2 == 0);
                Vector3 size = verticalLink
                    ? new Vector3(segLen * 1.15f, linkThickness * 1.85f, linkThickness * 0.85f)
                    : new Vector3(segLen * 1.15f, linkThickness * 0.85f, linkThickness * 1.85f);
                AppendBox(verts, norms, uvs, tris, center, size);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        private static Mesh BuildFacetedRingStackMesh(Vector3[][] rings, int sides)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r < rings.Length - 1; r++)
            {
                float v0 = r / (float)(rings.Length - 1);
                float v1 = (r + 1) / (float)(rings.Length - 1);
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    Vector3 a = rings[r][s];
                    Vector3 b = rings[r + 1][s];
                    Vector3 c = rings[r + 1][sn];
                    Vector3 d = rings[r][sn];
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (n.sqrMagnitude < 0.0001f) n = Vector3.up;

                    int bi = verts.Count;
                    verts.Add(a); norms.Add(n); uvs.Add(new Vector2(s / (float)sides, v0));
                    verts.Add(b); norms.Add(n); uvs.Add(new Vector2(s / (float)sides, v1));
                    verts.Add(c); norms.Add(n); uvs.Add(new Vector2((s + 1) / (float)sides, v1));
                    verts.Add(d); norms.Add(n); uvs.Add(new Vector2((s + 1) / (float)sides, v0));
                    tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
                    tris.Add(bi); tris.Add(bi + 2); tris.Add(bi + 3);
                }
            }

            // Cap top cleanly
            int topIdx = rings.Length - 1;
            Vector3 topCenter = Vector3.zero;
            for (int s = 0; s < sides; s++) topCenter += rings[topIdx][s];
            topCenter /= sides;
            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                AddFlatTriangle(verts, norms, uvs, tris, rings[topIdx][s], topCenter, rings[topIdx][sn], Vector3.up);
            }

            return BuildMesh(verts, norms, uvs, tris);
        }

        private static void AppendCrystalPrism(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 offset, Quaternion rot, float radius, float height, int sides)
        {
            float baseH = height * 0.72f;
            var ring0 = new Vector3[sides];
            var ring1 = new Vector3[sides];
            Vector3 apex = offset + rot * new Vector3(0f, height, 0f);
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                ring0[s] = offset + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                ring1[s] = offset + rot * new Vector3(Mathf.Cos(a) * radius * 0.86f, baseH, Mathf.Sin(a) * radius * 0.86f);
            }

            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                Vector3 nSide = Vector3.Cross(ring1[s] - ring0[s], ring1[sn] - ring0[s]).normalized;
                AddFlatQuad(verts, norms, uvs, tris, ring0[s], ring1[s], ring1[sn], ring0[sn], nSide);

                Vector3 nTip = Vector3.Cross(apex - ring1[s], ring1[sn] - ring1[s]).normalized;
                AddFlatTriangle(verts, norms, uvs, tris, ring1[s], apex, ring1[sn], nTip);
            }
        }

        private static void AppendArcRail(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            float rad0, float rad1, float radius, float centerY, float width, float height, int segs)
        {
            float rIn = radius - width * 0.5f;
            float rOut = radius + width * 0.5f;
            float y0 = centerY - height * 0.5f;
            float y1 = centerY + height * 0.5f;

            for (int s = 0; s < segs; s++)
            {
                float a0 = Mathf.Lerp(rad0, rad1, s / (float)segs);
                float a1 = Mathf.Lerp(rad0, rad1, (s + 1) / (float)segs);
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c0 * rIn, y1, s0 * rIn), new Vector3(c0 * rOut, y1, s0 * rOut), new Vector3(c1 * rOut, y1, s1 * rOut), new Vector3(c1 * rIn, y1, s1 * rIn), Vector3.up);
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c1 * rIn, y0, s1 * rIn), new Vector3(c1 * rOut, y0, s1 * rOut), new Vector3(c0 * rOut, y0, s0 * rOut), new Vector3(c0 * rIn, y0, s0 * rIn), Vector3.down);
                Vector3 nOut = new Vector3((c0 + c1) * 0.5f, 0f, (s0 + s1) * 0.5f).normalized;
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c0 * rOut, y0, s0 * rOut), new Vector3(c0 * rOut, y1, s0 * rOut), new Vector3(c1 * rOut, y1, s1 * rOut), new Vector3(c1 * rOut, y0, s1 * rOut), nOut);
                AddFlatQuad(verts, norms, uvs, tris, new Vector3(c1 * rIn, y0, s1 * rIn), new Vector3(c1 * rIn, y1, s1 * rIn), new Vector3(c0 * rIn, y1, s0 * rIn), new Vector3(c0 * rIn, y0, s0 * rIn), -nOut);
            }
        }

        private static void AppendTaperedPrism(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 offset, float yBot, float yTop, float rBot, float rTop, int sides)
        {
            var ring0 = new Vector3[sides];
            var ring1 = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                ring0[s] = offset + new Vector3(Mathf.Cos(a) * rBot, yBot, Mathf.Sin(a) * rBot);
                ring1[s] = offset + new Vector3(Mathf.Cos(a) * rTop, yTop, Mathf.Sin(a) * rTop);
            }

            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                Vector3 nSide = Vector3.Cross(ring1[s] - ring0[s], ring1[sn] - ring0[s]).normalized;
                if (nSide.sqrMagnitude < 0.0001f) nSide = Vector3.forward;
                AddFlatQuad(verts, norms, uvs, tris, ring0[s], ring1[s], ring1[sn], ring0[sn], nSide);
            }
        }

        private static void AppendBox(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 p010 = center + new Vector3(-h.x, h.y, -h.z);
            Vector3 p011 = center + new Vector3(-h.x, h.y, h.z);
            Vector3 p100 = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 p101 = center + new Vector3(h.x, -h.y, h.z);
            Vector3 p110 = center + new Vector3(h.x, h.y, -h.z);
            Vector3 p111 = center + new Vector3(h.x, h.y, h.z);

            AddFlatQuad(verts, norms, uvs, tris, p000, p010, p110, p100, Vector3.back);
            AddFlatQuad(verts, norms, uvs, tris, p101, p111, p011, p001, Vector3.forward);
            AddFlatQuad(verts, norms, uvs, tris, p001, p011, p010, p000, Vector3.left);
            AddFlatQuad(verts, norms, uvs, tris, p100, p110, p111, p101, Vector3.right);
            AddFlatQuad(verts, norms, uvs, tris, p010, p011, p111, p110, Vector3.up);
            AddFlatQuad(verts, norms, uvs, tris, p001, p000, p100, p101, Vector3.down);
        }

        private static void AppendExtrudedQuadPrism(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float depth)
        {
            Vector3 hz = new Vector3(0f, 0f, depth * 0.5f);
            Vector3 f0 = p0 - hz, f1 = p1 - hz, f2 = p2 - hz, f3 = p3 - hz;
            Vector3 b0 = p0 + hz, b1 = p1 + hz, b2 = p2 + hz, b3 = p3 + hz;

            AddFlatQuad(verts, norms, uvs, tris, f0, f1, f2, f3, Vector3.back);
            AddFlatQuad(verts, norms, uvs, tris, b3, b2, b1, b0, Vector3.forward);

            Vector3 n01 = Vector3.Cross(f1 - f0, b0 - f0).normalized;
            AddFlatQuad(verts, norms, uvs, tris, f0, b0, b1, f1, n01);
            Vector3 n12 = Vector3.Cross(f2 - f1, b1 - f1).normalized;
            AddFlatQuad(verts, norms, uvs, tris, f1, b1, b2, f2, n12);
            Vector3 n23 = Vector3.Cross(f3 - f2, b2 - f2).normalized;
            AddFlatQuad(verts, norms, uvs, tris, f2, b2, b3, f3, n23);
            Vector3 n30 = Vector3.Cross(f0 - f3, b3 - f3).normalized;
            AddFlatQuad(verts, norms, uvs, tris, f3, b3, b0, f0, n30);
        }

        private static void AddFlatQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int bi = verts.Count;
            verts.Add(a); norms.Add(n); uvs.Add(new Vector2(0f, 0f));
            verts.Add(b); norms.Add(n); uvs.Add(new Vector2(0f, 1f));
            verts.Add(c); norms.Add(n); uvs.Add(new Vector2(1f, 1f));
            verts.Add(d); norms.Add(n); uvs.Add(new Vector2(1f, 0f));
            tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
            tris.Add(bi); tris.Add(bi + 2); tris.Add(bi + 3);
        }

        private static void AddFlatTriangle(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            int bi = verts.Count;
            verts.Add(a); norms.Add(n); uvs.Add(new Vector2(0f, 0f));
            verts.Add(b); norms.Add(n); uvs.Add(new Vector2(0.5f, 1f));
            verts.Add(c); norms.Add(n); uvs.Add(new Vector2(1f, 0f));
            tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
        }

        private static Mesh BuildMesh(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
        {
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
