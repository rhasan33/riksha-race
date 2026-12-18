using System.Collections.Generic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// Builds a row of Dhaka mixed-use buildings along one side of a street segment: open shops
    /// on the ground floor with lit shelves, awnings and Bangla signboards, then floors of
    /// grilled windows, balconies with laundry, AC units and pipes, and a roof of water tanks,
    /// stair rooms and the rebar left for the next floor.
    /// </summary>
    public sealed class BuildingKit
    {
        private const float GroundFloor = 3.9f;
        private const float Floor = 3.0f;
        private const float ShopDepth = 3.2f;
        private const int SignCount = 16;

        private readonly MaterialLibrary lib;
        private readonly System.Random random;
        private MeshBuilder mesh;
        private float side;
        private float line;

        public BuildingKit(MaterialLibrary lib, System.Random random)
        {
            this.lib = lib;
            this.random = random;
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);
        private bool Chance(double p) => random.NextDouble() < p;

        /// <summary>
        /// A point <paramref name="depth"/> metres back from the building line (negative is over the
        /// footpath), <paramref name="y"/> up and <paramref name="z"/> along the street.
        /// </summary>
        private Vector3 P(float depth, float y, float z) => new Vector3(side * (line + depth), y, z);

        /// <summary>A box between two depths, heights and street positions.</summary>
        private void Block(Material m, float d0, float d1, float y0, float y1, float z0, float z1, float tile = 2f, bool bottom = false)
        {
            var a = P(d0, y0, z0);
            var b = P(d1, y1, z1);
            mesh.Box(m, Vector3.Min(a, b), Vector3.Max(a, b), tile, bottom);
        }

        /// <summary>A face on the street side at <paramref name="depth"/>, facing the road.</summary>
        private void Front(Material m, float depth, float y0, float y1, float z0, float z1, float tile = 2f, Rect? uv = null)
        {
            var c = P(depth, (y0 + y1) / 2, (z0 + z1) / 2);
            // facing the road means the normal points towards -side in x
            mesh.Face(m, c, new Vector3(0, 0, -side * (z1 - z0)), new Vector3(0, y1 - y0, 0), tile, uv);
        }

        /// <summary>
        /// Builds the buildings for <paramref name="length"/> metres of street into
        /// <paramref name="segment"/>, on the side given by <paramref name="streetSide"/> with
        /// fronts at <paramref name="buildingLine"/>. Adds each shop counter's street position to <paramref name="shops"/>.
        /// </summary>
        public void Build(Transform segment, float streetSide, float buildingLine, float length, List<float> shops)
        {
            side = streetSide;
            line = buildingLine;
            mesh = new MeshBuilder();
            var z = 0f;
            while (z < length - 0.5f)
            {
                var width = Mathf.Min(Rand(7f, 12f), length - z);
                if (length - z - width < 4f) width = length - z;
                Building(z, z + width, shops);
                z += width;
            }

            mesh.Build(segment, side < 0 ? "BuildingsLeft" : "BuildingsRight");
        }

        /// <summary>
        /// Tall residential towers (10 to 16 floors) set back behind the shophouses, as on
        /// Khilgaon's main roads. Not every stretch has one.
        /// </summary>
        public void Towers(Transform segment, float streetSide, float buildingLine, float length)
        {
            if (!Chance(0.6)) return;
            side = streetSide;
            line = buildingLine;
            mesh = new MeshBuilder();
            var width = Rand(13f, 19f);
            var z0 = Rand(0f, Mathf.Max(0f, length - width));
            var floors = random.Next(10, 17);
            var height = GroundFloor + (floors - 1) * Floor;
            var facade = Parts.Pick(lib.facades, random, lib.white);
            Block(facade, 0f, Rand(14f, 18f), 0f, height, z0, z0 + width, 2.5f);
            UpperFloors(z0, z0 + width, floors, facade, lib.roof);
            Roof(z0, z0 + width, 16f, height, facade);
            mesh.Build(segment, side < 0 ? "TowersLeft" : "TowersRight");
        }

        private void Building(float z0, float z1, List<float> shops)
        {
            var floors = random.Next(4, 9);
            var depth = Rand(11f, 15f);
            var height = GroundFloor + (floors - 1) * Floor;
            var facade = Parts.Pick(lib.facades, random, lib.white);
            var trim = lib.roof;
            const float gap = 0.06f;
            var a = z0 + gap;
            var b = z1 - gap;

            // the body above the shops, and the slab between shops and the first floor
            Block(facade, 0f, depth, GroundFloor, height, a, b, 2.5f);
            Block(trim, -0.2f, 0.4f, GroundFloor - 0.25f, GroundFloor + 0.05f, a, b, 2f, true);
            // back of the ground floor behind the shops
            Block(facade, ShopDepth, depth, 0f, GroundFloor, a, b, 2.5f);

            Shops(a, b, facade, shops);
            UpperFloors(a, b, floors, facade, trim);
            Roof(a, b, depth, height, facade);
        }

        // ------------------------------------------------------------------ shops
        private void Shops(float z0, float z1, Material facade, List<float> shops)
        {
            var width = z1 - z0;
            var count = Mathf.Clamp(Mathf.RoundToInt(width / Rand(3.2f, 4.5f)), 1, 3);
            var pillar = 0.45f;
            var bay = (width - pillar * (count + 1)) / count;
            Block(facade, 0f, ShopDepth, 0f, GroundFloor, z0, z0 + pillar, 2.5f);
            for (var i = 0; i < count; i++)
            {
                var s0 = z0 + pillar + i * (bay + pillar);
                var s1 = s0 + bay;
                Block(facade, 0f, ShopDepth, 0f, GroundFloor, s1, s1 + pillar, 2.5f);
                if (Chance(0.15)) ClosedShop(s0, s1);
                else
                {
                    OpenShop(s0, s1);
                    shops.Add((s0 + s1) / 2);
                }
            }
        }

        private void ClosedShop(float z0, float z1)
        {
            var top = Signboard(z0, z1);
            Front(lib.shutter, 0.1f, 0f, top, z0, z1, 1.2f);
        }

        private void OpenShop(float z0, float z1)
        {
            var top = Signboard(z0, z1);
            var floorY = 0.25f;
            // what the shop sells decides what lines its walls
            var kind = random.Next(4);
            var walls = kind == 1 ? lib.clothShop : kind == 3 ? lib.shopInterior : lib.goods;
            // the room: floor, ceiling, back and side walls facing inwards
            var mid = (z0 + z1) / 2;
            var w = z1 - z0;
            mesh.Face(lib.shopInterior, P(ShopDepth / 2, floorY, mid), new Vector3(0, 0, w), new Vector3(-ShopDepth, 0, 0), 1.5f);
            mesh.Face(lib.shopInterior, P(ShopDepth / 2, top, mid), new Vector3(0, 0, w), new Vector3(ShopDepth, 0, 0), 1.5f);
            Front(walls, ShopDepth - 0.02f, floorY, top, z0, z1, 1f, new Rect(Rand(0f, 0.5f), 0, Mathf.Max(1f, w / 2.6f), 1.2f));
            foreach (var end in new[] { z0, z1 })
            {
                var inward = end == z0 ? 1f : -1f;
                var c = P(ShopDepth / 2, (floorY + top) / 2, end);
                mesh.Face(walls, c, new Vector3(-inward * ShopDepth, 0, 0), new Vector3(0, top - floorY, 0), 1f,
                    new Rect(Rand(0f, 0.5f), 0, ShopDepth / 2.6f, 1.2f));
            }

            // step up from the footpath, counter with goods, tube light
            Block(lib.kerb, -0.3f, ShopDepth, 0f, floorY, z0, z1, 1f);
            if (Chance(0.75))
            {
                var cz0 = z0 + 0.3f;
                var cz1 = z1 - Rand(0.6f, 1.2f);
                Block(lib.shopInterior, 0.25f, 0.85f, floorY, floorY + 0.95f, cz0, cz1, 1f);
                Front(lib.goods, 0.24f, floorY + 0.15f, floorY + 0.9f, cz0, cz1, 1f, new Rect(Rand(0f, 0.6f), 0.02f, (cz1 - cz0) / 2.6f, 0.3f));
                // jars and packets on the counter
                for (var x = cz0 + 0.15f; x < cz1 - 0.2f; x += Rand(0.25f, 0.45f))
                    Block(lib.goods, 0.35f, 0.6f, floorY + 0.95f, floorY + 0.95f + Rand(0.15f, 0.35f), x, x + 0.18f, 0.6f);
            }

            Block(lib.tubeLight, 0.4f, 0.48f, top - 0.12f, top - 0.06f, mid - 0.6f, mid + 0.6f, 1f, true);
            // the rolled-up shutter in its box behind the signboard
            Block(lib.shutter, -0.2f, 0.3f, top, top + 0.3f, z0, z1, 1f, true);
            if (Chance(0.5)) Awning(z0, z1, top);
            // sacks and crates spilling onto the footpath
            if (Chance(0.4))
                for (var k = 0; k < random.Next(1, 4); k++)
                {
                    var x = Rand(z0 + 0.2f, z1 - 0.7f);
                    Block(lib.goods, -Rand(0.3f, 0.9f), -0.05f, 0f, Rand(0.4f, 0.8f), x, x + Rand(0.4f, 0.6f), 0.8f);
                }
        }

        /// <summary>A big flex signboard across the top of the shop front; returns its lower edge.</summary>
        private float Signboard(float z0, float z1)
        {
            var y1 = GroundFloor - Rand(0.05f, 0.2f);
            // a 4:1 sign, but never taller than 1.3 m or shorter than 0.8 m
            var y0 = y1 - Mathf.Clamp((z1 - z0 + 0.3f) / 4f, 0.8f, 1.3f);
            var row = random.Next(SignCount);
            var uv = new Rect(0, 1f - (row + 1f) / SignCount, 1f, 1f / SignCount);
            Block(lib.wire, -0.42f, -0.22f, y0 - 0.04f, y1 + 0.04f, z0 - 0.12f, z1 + 0.12f, 1f, true);
            Front(lib.signs, -0.43f, y0, y1, z0 - 0.08f, z1 + 0.08f, 1f, uv);
            return y0;
        }

        private void Awning(float z0, float z1, float top)
        {
            var row = random.Next(4);
            var reach = Rand(1.0f, 1.6f);
            var drop = Rand(0.35f, 0.6f);
            var y = top - 0.05f;
            var c = P(-reach / 2 - 0.3f, y - drop / 2, (z0 + z1) / 2);
            var across = new Vector3(0, 0, side * (z1 - z0 + 0.2f));
            var slope = new Vector3(side * (reach + 0.0001f), drop, 0);
            mesh.Face(lib.awning, c, across, slope, 1f, new Rect(0, 0.75f - row * 0.25f, (z1 - z0) / 1.2f, 0.25f), true);
            // the valance hanging from the front edge
            var edge = P(-reach - 0.3f, y - drop - 0.12f, (z0 + z1) / 2);
            mesh.Face(lib.awning, edge, across, new Vector3(0, 0.24f, 0), 1f, new Rect(0, 0.75f - row * 0.25f, (z1 - z0) / 1.2f, 0.06f), true);
        }

        // ------------------------------------------------------------------ upper floors
        private void UpperFloors(float z0, float z1, int floors, Material facade, Material trim)
        {
            var width = z1 - z0;
            var bays = Mathf.Max(1, Mathf.RoundToInt(width / Rand(2.6f, 3.3f)));
            var bay = width / bays;
            // balconies stack up whole columns, as they do on real blocks
            var balconyColumns = new bool[bays];
            for (var i = 0; i < bays; i++) balconyColumns[i] = Chance(0.4);
            var grilles = Chance(0.7);
            var pipeZ = Chance(0.5) ? z0 + 0.25f : z1 - 0.25f;
            Block(lib.pole, -0.12f, 0f, 0f, GroundFloor + (floors - 1) * Floor, pipeZ - 0.06f, pipeZ + 0.06f, 1f);

            for (var f = 1; f < floors; f++)
            {
                var y = GroundFloor + (f - 1) * Floor;
                // a thin floor band marks each slab
                Block(trim, -0.06f, 0.02f, y - 0.06f, y + 0.12f, z0, z1, 2f, true);
                for (var i = 0; i < bays; i++)
                {
                    var b0 = z0 + i * bay;
                    var b1 = b0 + bay;
                    if (balconyColumns[i]) Balcony(b0, b1, y, facade, trim);
                    else Window(b0 + 0.45f, b1 - 0.45f, y + 0.9f, y + 2.35f, trim, grilles);
                }
            }
        }

        private void Window(float z0, float z1, float y0, float y1, Material trim, bool grille)
        {
            if (z1 - z0 < 0.6f) return;
            Front(lib.windowGlass, -0.01f, y0, y1, z0, z1, 1f);
            // frame
            Block(trim, -0.08f, 0f, y0 - 0.08f, y0, z0 - 0.08f, z1 + 0.08f, 1f, true);
            Block(trim, -0.08f, 0f, y1, y1 + 0.06f, z0 - 0.08f, z1 + 0.08f, 1f, true);
            Block(trim, -0.08f, 0f, y0, y1, z0 - 0.08f, z0, 1f);
            Block(trim, -0.08f, 0f, y0, y1, z1, z1 + 0.08f, 1f);
            // concrete sunshade over the window
            Block(trim, -0.55f, 0f, y1 + 0.18f, y1 + 0.26f, z0 - 0.25f, z1 + 0.25f, 1.5f, true);
            if (grille)
            {
                for (var z = z0 + 0.12f; z < z1; z += 0.16f)
                    Block(lib.grille, -0.2f, -0.17f, y0, y1, z, z + 0.025f, 1f);
                Block(lib.grille, -0.2f, -0.14f, (y0 + y1) / 2, (y0 + y1) / 2 + 0.03f, z0, z1, 1f);
                Block(lib.grille, -0.2f, 0f, y0 - 0.03f, y0, z0, z1, 1f);
                Block(lib.grille, -0.2f, 0f, y1, y1 + 0.03f, z0, z1, 1f);
            }

            if (Chance(0.3))
            {
                // split AC unit under the window, with its drip stain
                var az = Rand(z0, z1 - 0.8f);
                Block(lib.white, -0.32f, 0f, y0 - 0.75f, y0 - 0.2f, az, az + 0.8f, 1f, true);
                Block(lib.wire, -0.33f, -0.31f, y0 - 0.65f, y0 - 0.3f, az + 0.45f, az + 0.75f, 1f);
            }
        }

        private void Balcony(float z0, float z1, float y, Material facade, Material trim)
        {
            const float reach = 1.1f;
            // door and window at the back of the balcony
            Front(lib.windowGlass, -0.01f, y + 0.1f, y + 2.3f, z0 + 0.5f, z1 - 0.5f, 1f);
            Block(trim, -reach, 0f, y - 0.05f, y + 0.12f, z0 + 0.1f, z1 - 0.1f, 1.5f, true);
            // a parapet of the wall colour or an iron grille, often enclosed to the next slab
            if (Chance(0.5))
            {
                Block(facade, -reach, -reach + 0.12f, y + 0.12f, y + 1.0f, z0 + 0.1f, z1 - 0.1f, 2.5f);
            }
            else
            {
                Block(lib.grille, -reach, -reach + 0.05f, y + 0.95f, y + 1.0f, z0 + 0.1f, z1 - 0.1f, 1f);
                for (var z = z0 + 0.15f; z < z1 - 0.1f; z += 0.14f)
                    Block(lib.grille, -reach, -reach + 0.03f, y + 0.12f, y + 0.95f, z, z + 0.025f, 1f);
            }

            if (Chance(0.45))
            {
                // grilled-in balcony, very common for security
                for (var z = z0 + 0.15f; z < z1 - 0.1f; z += 0.22f)
                    Block(lib.grille, -reach, -reach + 0.03f, y + 1.0f, y + Floor - 0.1f, z, z + 0.02f, 1f);
            }

            if (Chance(0.6))
            {
                // laundry on a line across the balcony
                var lineY = y + Rand(1.9f, 2.3f);
                var z = z0 + 0.25f;
                while (z < z1 - 0.5f)
                {
                    var w = Rand(0.35f, 0.9f);
                    var cloth = random.Next(8);
                    var drop = Rand(0.5f, 1.1f);
                    var c = P(-reach + 0.35f, lineY - drop / 2, z + w / 2);
                    mesh.Face(lib.cloth, c, new Vector3(0, 0, side * w), new Vector3(0, drop, 0), 1f,
                        new Rect(cloth / 8f, 0, 1f / 8f * Mathf.Min(1f, w), drop / 1.2f), true);
                    z += w + Rand(0.05f, 0.25f);
                }
            }

            if (Chance(0.4))
            {
                // potted plants on the ledge
                for (var z = z0 + 0.3f; z < z1 - 0.4f; z += Rand(0.4f, 0.8f))
                {
                    Block(lib.brick, -reach + 0.02f, -reach + 0.25f, y + 1.0f, y + 1.22f, z, z + 0.22f, 0.5f);
                    Block(lib.foliage, -reach - 0.02f, -reach + 0.3f, y + 1.22f, y + 1.5f, z - 0.05f, z + 0.27f, 0.5f);
                }
            }
        }

        // ------------------------------------------------------------------ roof
        private void Roof(float z0, float z1, float depth, float height, Material facade)
        {
            const float wall = 0.15f;
            Block(facade, 0f, wall, height, height + 1.0f, z0, z1, 2.5f);
            Block(facade, depth - wall, depth, height, height + 1.0f, z0, z1, 2.5f);
            Block(facade, 0f, depth, height, height + 1.0f, z0, z0 + wall, 2.5f);
            Block(facade, 0f, depth, height, height + 1.0f, z1 - wall, z1, 2.5f);
            Block(lib.roof, 0f, depth, height - 0.05f, height + 0.02f, z0, z1, 3f);

            // stair room
            if (Chance(0.7))
            {
                var sz = Rand(z0 + 1f, z1 - 3.5f);
                Block(facade, depth * 0.4f, depth * 0.4f + 3f, height, height + 2.6f, sz, sz + 2.5f, 2.5f);
            }

            // black plastic water tanks on stands
            for (var t = 0; t < random.Next(1, 4); t++)
            {
                var c = P(Rand(1.5f, depth - 1.5f), height, Rand(z0 + 1f, z1 - 1f));
                mesh.Box(lib.pole, c + new Vector3(-0.5f, 0, -0.5f), c + new Vector3(0.5f, 0.6f, 0.5f), 1f);
                mesh.Cylinder(lib.waterTank, c + Vector3.up * 0.6f, Rand(0.55f, 0.7f), Rand(1.1f, 1.5f));
            }

            // rebar sticking out of the columns, waiting for another floor
            if (Chance(0.45))
                foreach (var d in new[] { 0.3f, depth - 0.3f })
                foreach (var z in new[] { z0 + 0.3f, z1 - 0.3f })
                    for (var k = 0; k < 4; k++)
                        Block(lib.rust, d + (k % 2) * 0.12f, d + (k % 2) * 0.12f + 0.03f, height, height + Rand(0.8f, 1.6f), z + (k / 2) * 0.12f, z + (k / 2) * 0.12f + 0.03f, 1f);
        }
    }
}
