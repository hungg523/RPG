using System.Numerics;
using Rpg.Content;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class MapGenerationExpansionTests
{
    [Fact]
    public void GeneratedMapsMeetExpansionAndDeterminismContracts()
    {
        Assert.Equal(100, ProceduralMapGenerator.GridWidth);
        Assert.Equal(52, ProceduralMapGenerator.GridHeight);
        Assert.Equal(-12, ProceduralMapGenerator.GridOriginX);
        Assert.Equal(-26, ProceduralMapGenerator.GridOriginY);
        var maps = SliceCatalogFactory.CreateSliceCatalog().Maps.Values.ToArray();
        Assert.Equal(14, maps.Length);
        foreach (var data in maps)
        {
            var a = ProceduralMapGenerator.Generate(data, 0x12345678UL);
            var b = ProceduralMapGenerator.Generate(data, 0x12345678UL);
            Assert.InRange(a.EstimateMemoryBytes(), 1024, 16383);
            Assert.True(a.CountWalkableTiles() > (data.Layout == MapLayoutKey.Hub ? 100 : 150), data.Id);
            Assert.Equal(a.Tiles, b.Tiles);
            Assert.Equal(a.Props, b.Props);
            Assert.Equal(a.Interactives.Select(x => (x.Kind,x.Position)), b.Interactives.Select(x => (x.Kind,x.Position)));
            if (data.Layout == MapLayoutKey.Hub)
            {
                for (int x=0;x<a.Width;x++) for(int y=0;y<a.Height;y++) if(a.Tiles[x,y]==MapTileType.Floor)
                {
                    var pos = a.GridToWorldCenter(x,y);
                    Assert.InRange(pos.X, -3f, 10.999f); Assert.InRange(pos.Y, -7f, 7.999f);
                }
            }
            else
            {
                Assert.Equal(1, a.Interactives.Count(x=>x.Kind==MapInteractiveKind.DevotionShrine));
                Assert.Equal(1, a.Interactives.Count(x=>x.Kind==MapInteractiveKind.SecretBarrier));
                Assert.Equal(1, a.Interactives.Count(x=>x.Kind==MapInteractiveKind.TreasureTrove));
                Assert.Contains(a.Interactives, x=>x.Kind==MapInteractiveKind.FlameVein);
                if(data.SizePreset != MapSizePreset.Small) Assert.Contains(a.Interactives,x=>x.Kind==MapInteractiveKind.HealingWell);
                Assert.InRange(a.Props.Count,20,42);
                Assert.All(a.Props,p=>Assert.Contains(MapBiomePropCatalog.GetDescriptors(data.Tileset),d=>d.PropType==p.PropType));
                AssertReachable(a,a.ExitPortalPosition);
                foreach(var cp in data.Checkpoints) AssertReachable(a,cp);
                foreach(var i in a.Interactives.Where(x=>x.Kind is not (MapInteractiveKind.SecretBarrier or MapInteractiveKind.TreasureTrove))) AssertReachable(a,i.Position);
                var secretBarrier = a.Interactives.Single(x => x.Kind == MapInteractiveKind.SecretBarrier);
                a.TryBreakSecretWallAt(secretBarrier.Position);
                AssertReachable(a, a.Interactives.Single(x => x.Kind == MapInteractiveKind.TreasureTrove).Position);
                foreach(var sp in a.SpawnAnchors) AssertReachable(a,sp);
                foreach(var p in a.Props.Where(x=>x.BlocksMovement))
                {
                    Assert.True(a.IsFootprintWalkable(p.Position + new Vector2(p.CollisionRadius + GeneratedMapInstance.PlayerCollisionRadiusMeters + .1f,0)) || a.GetTileAtWorld(p.Position)==MapTileType.Floor);
                    Assert.DoesNotContain(data.Checkpoints,pnt=>Vector2.Distance(p.Position,pnt)<3.5f);
                    Assert.DoesNotContain(a.SpawnAnchors,pnt=>Vector2.Distance(p.Position,pnt)<3.5f);
                }
            }
            if(data.Layout==MapLayoutKey.ArenaSingle) Assert.Equal(MapTileType.BossDoor,a.GetTileAtWorld(new Vector2(10.5f,0f)));
        }
    }

    private static void AssertReachable(GeneratedMapInstance map, Vector2 target)
    {
        var start=map.WorldToGrid(map.EntryPortalPosition); var end=map.WorldToGrid(target);
        var q=new Queue<(int X,int Y)>(); var seen=new HashSet<(int,int)>(); q.Enqueue(start); seen.Add(start);
        while(q.Count>0){var p=q.Dequeue(); foreach(var d in new[]{(1,0),(-1,0),(0,1),(0,-1)}){var n=(p.X+d.Item1,p.Y+d.Item2); if(!map.InBounds(n.Item1,n.Item2)||!seen.Add(n))continue; if(map.GetTileGrid(n.Item1,n.Item2) is MapTileType.Floor or MapTileType.Bridge or MapTileType.BossDoor)q.Enqueue(n);}}
        Assert.Contains((end.Gx,end.Gy),seen);
    }
}
