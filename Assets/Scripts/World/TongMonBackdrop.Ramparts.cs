using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        // Walls in Tools/Blender/tong_mon.py share fade IDs in 8 x 8 plan cells.
        // Keep the roof, brickwork and pier in the same cell when the player passes behind.
        private static int WallCell(Vector2 p) => 60000
            + 30 * Mathf.FloorToInt((p.y + 104f) / 8f) + Mathf.FloorToInt((p.x + 120f) / 8f);

        private static float ElevationAt(Vector2 p, float level) => p.y * SinElevation + level * CosElevation;

        private Transform Detail(Front part, int id, float x, float v, float front, float width,
            float height, bool mirror = false) =>
            PlaceArt(part.ToString(), fronts[(int)part], id, x, v, front, width, height, mirror);

        // A north-running ridge or stair rail has its long axis on the slope
        // instead of the vertical plane used for a building front.
        private void Incline(Front part, int id, float x, float v, float front, float width,
            float rise, float depthChange)
        {
            Transform t = Detail(part, id, x, v, front, width, rise);
            float angle = Mathf.Atan2(depthChange, rise);
            t.rotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0, 0);
            Vector3 scale = t.localScale;
            scale.y *= CosElevation / Mathf.Cos(angle);
            t.localScale = scale;
        }

        private enum Boundary { Rampart, Tiled, Yard, Terrace }

        // Crop at whole brick, tile or parapet intervals. Reuse the same slice
        // across walls. The one-pixel sprite outline must not divide a long run.
        private readonly Dictionary<(Front, int), Sprite> wallSpans = new();

        private Sprite RepeatingSpan(Front kind, float width)
        {
            Sprite source = fronts[(int)kind];
            int period = kind switch
            {
                Front.Terrace => 32,
                Front.WallTiles => 7,
                Front.Masonry => 16,
                _ => 14
            };
            Rect rect = source.rect;
            bool rail = kind == Front.Terrace;
            int count = Mathf.Clamp(Mathf.RoundToInt(width*(rail ? .75f : 28f/period)),1,rail ? 6 : 224/period);
            var key = (kind,count);
            if (wallSpans.TryGetValue(key,out Sprite sprite)) return sprite;
            if (!rail) rect.x += 1;
            rect.width = count * period + (rail ? 13 : 0);
            sprite = Sprite.Create(source.texture,rect,new Vector2(.5f,0),
                source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name = source.name;
            wallSpans.Add(key,sprite);
            return sprite;
        }

        private void BoundaryRun(Boundary style, float baseZ, float height, params Vector2[] points)
        {
            bool yard = style == Boundary.Yard, terrace = style == Boundary.Terrace;
            bool battlements = style == Boundary.Rampart;
            float roofBase = battlements ? -.44f : yard ? -.70f : -.88f;
            float roofHeight = battlements ? 1.32f : yard ? .87f : 1.05f;
            float reach = yard ? .60f : .98f;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = points[i-1], b = points[i];
                if (a.x > b.x || (a.x == b.x && a.y > b.y)) (a,b) = (b,a);
                Vector2 delta = b-a;
                bool side = Mathf.Abs(delta.x) < .01f;
                float yaw = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                // Split the long spans at the same grid lines as the baked wall.
                float first = side ? a.y : a.x, last = side ? b.y : b.x;
                for (float at = first; at < last - .001f;)
                {
                    float next = Mathf.Min(last, 8f * (Mathf.Floor(at / 8f) + 1));
                    if (last-next<.79f) next = last;
                    else if (next-at<.79f) next = Mathf.Min(next+8f,last);
                    Vector2 from = Vector2.Lerp(a, b, (at-first)/(last-first));
                    Vector2 to = Vector2.Lerp(a, b, (next-first)/(last-first));
                    at = next;
                    Vector2 c = (from+to)*.5f;
                    int id = WallCell(c);
                    float width = Vector2.Distance(from,to);
                    float top = ElevationAt(c,baseZ+height);
                    if (side)
                    {
                        float depth = terrace ? 1.71f : battlements ? 1.32f : .33f;
                        float v = ElevationAt(from,baseZ+height) - .045f;
                        // Cap the near end below the lane in screen space. At full
                        // height the south wall hides the road through both gates.
                        if (battlements && Mathf.Abs(c.x) == 69 && Mathf.Approximately(to.y, -47.8f))
                            width -= 4.6f;
                        Incline(terrace ? Front.Handrail : Front.WallSpine, id, c.x, v,
                            from.y-depth, terrace ? .46f : yard ? 1.13f : 1.75f,
                            width*.5f+.09f, (width+.18f)*CosElevation);
                        continue;
                    }
                    void Span(Front kind, float bottom, float zFront, float h)
                    {
                        Sprite art = RepeatingSpan(kind,width);
                        Transform t = PlaceArt(kind.ToString(),art,id,c.x,bottom,c.y-zFront,
                            width+(terrace ? .47f : .028f),h);
                        t.rotation = TongMonView.GroundRotation * Quaternion.Euler(0,-yaw,0);
                    }
                    if (terrace)
                    {
                        Span(Front.Terrace, top-.13f, .32f, 1.22f);
                    }
                    else
                    {
                        float bottom = ElevationAt(c,baseZ) - (yard ? .14f : .34f);
                        Span(yard ? Front.GardenWall : Front.Masonry,bottom,reach-.15f,top+roofBase-bottom+.14f);
                        Span(Front.WallTiles,top+roofBase,reach,roofHeight);
                    }
                }
            }
            if (terrace) return;
            foreach (Vector2 p in points)
            {
                // The central gatehouses have their own stone piers.
                if (Mathf.Abs(p.x) < 8) continue;
                // Side gates span the two terminal piers of each outer residence.
                if (yard && baseZ == 3.2f && Mathf.Abs(p.x) == 40.2f && Mathf.Abs(p.y+22.5f)<1.4f)
                    continue;
                int id = WallCell(p);
                if (battlements && Mathf.Abs(p.x) == 69 && p.y == -47.8f)
                {
                    Detail(Front.Newel,id,p.x,-24.87f,p.y-2.3f,1.88f,1.72f);
                    continue;
                }
                float v = ElevationAt(p,baseZ+height);
                float foot = ElevationAt(p,baseZ)-(yard ? .23f : .48f);
                Detail(Front.Pier,id,p.x,foot,p.y-reach-.49f,yard ? .86f : 1.83f,v-foot);
                Detail(Front.WallPeak,id,p.x,v+(yard ? -.26f : -.40f),p.y-reach-1.29f,
                    yard ? 1.86f : 3.23f,yard ? 1.36f : 2.08f);
            }
        }

        private void StairRails(float topY, float low, float high, float width)
        {
            float run = .34f * Mathf.Round((high-low)/.2f);
            float rise = run*SinElevation + (high-low)*CosElevation;
            float depth = run*CosElevation - (high-low)*SinElevation;
            float start = topY-run, bottom = start*SinElevation + low*CosElevation;
            for (int s=-1; s<=1; s+=2)
            {
                float x = (width*.5f+.275f)*s;
                int id = WallCell(new Vector2(x,start));
                Incline(Front.Handrail,id,x,bottom+.29f,start-.75f,.68f,rise,depth);
                Detail(Front.Newel,id,x,bottom-.21f,start-.92f,.94f,1.51f);
                Detail(Front.Newel,WallCell(new Vector2(x,topY)),x,bottom+rise-.19f,topY-1.26f,.89f,1.46f);
            }
        }

        // The banner poles at the stair landings were rendered without cloth.
        // Keep their base positions, shadow and collision for the stone lights.
        private void LandingLights(int leftId, float x, float y, float level)
        {
            for (int s=-1; s<=1; s+=2)
            {
                int id = s < 0 ? leftId : leftId+1;
                Vector2 pos = new(s*x,y);
                float v = ElevationAt(pos,level);
                trims[id] = new Vector4(v-.27f,x,0,0);
                Detail(Front.Lamp,id,pos.x,v-.05f,y-.42f,.94f,1.33f);
                GroundShadow(pos,1.7f);
            }
        }

        // Follow the outlines and gaps for roads, gates and streams in tong_mon_layout.py.
        private void PrepareRamparts()
        {
            BoundaryRun(Boundary.Rampart,0,2.7f,new(-64.2f,-26.1f),new(-69,-30.9f),new(-69,-42.2f));
            BoundaryRun(Boundary.Rampart,0,2.7f,new(-69,-47.8f),new(-69,-62),new(-7.65f,-62));
            BoundaryRun(Boundary.Rampart,0,2.7f,new(7.65f,-62),new(58.2f,-62));
            BoundaryRun(Boundary.Rampart,0,2.7f,new(61.4f,-62),new(69,-62),new(69,-47.8f));
            BoundaryRun(Boundary.Rampart,0,2.7f,new(69,-42.2f),new(69,-30.9f),new(64.2f,-26.1f));
            BoundaryRun(Boundary.Rampart,3.2f,2.5f,new(-62.6f,23.4f),new(-62.6f,-25.4f),new(-53.4f,-34.6f),new(-3.4f,-34.6f));
            BoundaryRun(Boundary.Rampart,3.2f,2.5f,new(3.4f,-34.6f),new(36.8f,-34.6f));
            BoundaryRun(Boundary.Rampart,3.2f,2.5f,new(40.4f,-34.6f),new(53.4f,-34.6f),new(62.6f,-25.4f),new(62.6f,23.4f));
            BoundaryRun(Boundary.Tiled,7.2f,2.4f,new(-48.6f,15),new(-48.6f,1.4f),new(-39.4f,-6.6f),new(-3.4f,-6.6f));
            BoundaryRun(Boundary.Tiled,7.2f,2.4f,new(3.4f,-6.6f),new(26.4f,-6.6f));
            BoundaryRun(Boundary.Tiled,7.2f,2.4f,new(29.6f,-6.6f),new(39.4f,-6.6f),new(48.6f,1.4f),new(48.6f,15));

            BoundaryRun(Boundary.Yard,7.2f,1.15f,new(-36.5f,3),new(-47.8f,3),new(-47.8f,17.3f),new(-28.7f,17.3f),new(-28.7f,3),new(-33.5f,3));
            BoundaryRun(Boundary.Yard,7.2f,1.15f,new(39.5f,5.7f),new(33.7f,5.7f),new(33.7f,21.3f),new(48.8f,21.3f),new(48.8f,5.7f),new(42.5f,5.7f));
            BoundaryRun(Boundary.Terrace,14.2f,0,new(-4.9f,44.3f),new(-15.9f,44.3f),new(-16.7f,45.2f),
                new(-16.7f,59),new(16.7f,59),new(16.7f,45.2f),new(15.9f,44.3f),new(4.9f,44.3f));

            for (int s=-1; s<=1; s+=2)
            {
                // The two world gates face east/west. Their posts are the
                // terminal piers of the ramparts on either side of the road.
                float sideX = s * 69;
                Detail(Front.SideGate,WallCell(new Vector2(sideX,-45)),sideX,-21.44f,-48.1f,4.24f,4.62f,s<0);

                int gate = s < 0 ? 4 : 5;
                float gx = s * 40.2f;
                trims[gate] = new Vector4(-depthHalf, 0, -1, 0);
                for (int j=-1; j<=1; j+=2)
                {
                    float y = -22.5f + 1.30f*j;
                    Detail(Front.Pier,gate,gx,y*.5f+3.2f*CosElevation-.17f,y-.42f,1.09f,2.06f);
                }
                Detail(Front.SideGate,gate,gx,-7.59f,-24.52f,3.26f,2.63f);
                BoundaryRun(Boundary.Yard,3.2f,1.15f,new(s*40.2f,-21.2f),new(s*40.2f,-11.2f),new(s*61.8f,-11.2f),
                    new(s*61.8f,-24.6f),new(s*53,-33.4f),new(s*40.2f,-33.4f),new(s*40.2f,-23.8f));
                BoundaryRun(Boundary.Terrace,11.6f,0,new(4.3f*s,16.4f),new(21.6f*s,16.4f),new(26.6f*s,21.4f),new(26.6f*s,33.6f));
                BoundaryRun(Boundary.Terrace,11.6f,0,new(26.6f*s,38.4f),new(26.6f*s,64));
                BoundaryRun(Boundary.Terrace,13.6f,0,new(34.2f*s,25.4f),new(56.6f*s,25.4f),new(59.6f*s,28.4f));
                for (int j=-1; j<=1; j+=2)
                {
                    Vector2 bridge = new(29.25f*s,36+j*1.875f);
                    Detail(Front.Bridge,WallCell(bridge),bridge.x,ElevationAt(bridge,11.6f)-.19f,
                        bridge.y-.40f,4.96f,3.05f,s<0);
                }

                // Front of the stone platform below the sanctuary, either side of the steps.
                for (int i=0; i<2; i++)
                {
                    float x = s*(7.75f+5.36f*i);
                    PlaceArt("Đá nền điện",RepeatingSpan(Front.Masonry,5.36f),WallCell(new Vector2(x,44)),
                        x,32.02f,43.91f,5.4f,2.38f);
                }
                Detail(Front.GatePier,2,s*3.36f,-14.94f,-35.89f,2.42f,3.76f);
                Detail(Front.GatePier,3,s*3.36f,2.52f,-7.90f,2.42f,3.76f);
            }
            Detail(Front.Lintel,2,0,-11.96f,-35.98f,7.62f,.83f);
            Detail(Front.Lintel,3,0,5.5f,-7.99f,7.62f,.83f);
            // Northern pass behind the sanctuary, centred on BACK_GATE.
            int north = WallCell(new Vector2(20,70.5f));
            float gateFoot = ElevationAt(new Vector2(20,70.5f),11.6f);
            foreach (int side in new[] {-1,1})
                Detail(Front.GatePier,north,20+2.28f*side,gateFoot-.21f,69.51f,1.36f,3.25f);
            Detail(Front.Lintel,north,20,gateFoot+2.54f,69.42f,5.3f,.7f);
            PlaceArt("Cổng hậu sơn",tiledArt,north,20,gateFoot+3.1f,69.25f,7.2f,2.9f);
            StairRails(-36,0,3.2f,7);
            StairRails(-8,3.2f,7.2f,7);
            StairRails(16,7.2f,11.6f,8);
            StairRails(44,11.6f,14.2f,9);
            LandingLights(88,5.6f,-38f,0);
            LandingLights(90,5.4f,-11f,3.2f);
            LandingLights(92,6f,12f,7.2f);
            LandingLights(94,5.8f,38f,11.6f);
        }
    }
}
