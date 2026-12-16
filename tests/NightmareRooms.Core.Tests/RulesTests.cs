using NightmareRooms.Core;
using Xunit;
using System.Diagnostics;
namespace NightmareRooms.Tests;
public class RulesTests
{
    [Fact] public void ThousandSeedsAreConnectedDeterministicAndBounded()
    {
        var times=new List<double>();var diversity=new HashSet<string>();int fallbacks=0;
        for(int seed=0;seed<1000;seed++)
        {
            var timer=Stopwatch.StartNew();var map=MansionGenerator.Generate(seed);times.Add(timer.Elapsed.TotalMilliseconds);fallbacks+=map.UsedFallback?1:0;
            Assert.Empty(map.Validate());Assert.Equal(10,map.Rooms.Count(r=>r.IsMain));Assert.InRange(map.Rooms.Count,10,12);
            Assert.Equal(10,map.Route(0,map.ExitId).Count);Assert.Equal(map.Fingerprint(),MansionGenerator.Generate(seed).Fingerprint());
            Assert.Equal(8,map.Rooms.Select(r=>r.Kind).Distinct().Count());diversity.Add(map.Fingerprint());
            foreach(var r in map.Rooms)
            {
                Assert.Contains(r.Id,map.ResidentSet(r.Id,null));
                foreach(var other in map.Rooms){var resident=map.ResidentSet(r.Id,other.Id);Assert.Contains(other.Id,resident);Assert.True(resident.Count<=8);}
            }
        }
        Assert.Equal(1000,diversity.Count);times.Sort();
        var report=$"1000 seeds: median {times[500]:F3} ms; p95 {times[950]:F3} ms; max {times[^1]:F3} ms; fallbacks {fallbacks}.\n";
        Directory.CreateDirectory("../../../../../docs");File.WriteAllText("../../../../../docs/generation-benchmark.txt",report);
    }
    [Fact] public void FallbackIsDeterministicAndValid(){var a=MansionGenerator.Generate(99,25,6,0);Assert.True(a.UsedFallback);Assert.Empty(a.Validate());Assert.Equal(a.Fingerprint(),MansionGenerator.Generate(99,25,6,0).Fingerprint());}
    [Theory] [InlineData(0)] [InlineData(4)] [InlineData(101)] public void InvalidCountsFailFast(int n)=>Assert.Throws<ArgumentOutOfRangeException>(()=>MansionGenerator.Generate(1,n));
    [Fact] public void BranchesCannotProvideShortcutsAroundProgression(){var map=MansionGenerator.Generate(19);foreach(var r in map.Rooms.Where(r=>!r.IsMain))Assert.Single(map.Exits(r.Id));}
    [Fact] public void StaminaExhaustsRecoversAndPauses()
    {
        var s=new Stamina();for(int i=0;i<300;i++)s.Tick(1f/60,true,true);Assert.True(s.Exhausted);float v=s.Value;
        s.Tick(10,false,false,true);Assert.Equal(v,s.Value);
        s.Tick(3,false,false);Assert.False(s.Exhausted);Assert.InRange(s.Value,20,100);s.Tick(100,false,false);Assert.Equal(100,s.Value);
    }
    [Fact] public void StandingWithSprintHeldDoesNotDrain(){var s=new Stamina();s.Tick(100,true,false);Assert.Equal(100,s.Value);}
    [Fact] public void StaminaEquivalentAcrossFrameRates()
    {
        var a=new Stamina();var b=new Stamina();for(int i=0;i<60;i++)a.Tick(1f/60,true,true);for(int i=0;i<120;i++)b.Tick(1f/120,true,true);Assert.InRange(Math.Abs(a.Value-b.Value),0,.002f);
    }
    [Fact] public void MonsterRemembersOnlyWhatItPerceived()
    {
        var b=new HuntBrain();b.Activate(new(0,0));b.Tick(.1f,true,new(3,4),null,false);Assert.Equal(HuntState.Stalk,b.State);
        b.Tick(2,true,new(4,5),null,false);Assert.Equal(HuntState.Chase,b.State);
        b.Tick(3,false,new(99,99),null,false);Assert.Equal(HuntState.Search,b.State);Assert.Equal(new Point(4,5),b.Target);
        b.Tick(8,false,new(88,88),null,false);Assert.Equal(HuntState.Retreat,b.State);
    }
    [Fact] public void HearingInvestigatesThenSearches(){var b=new HuntBrain();b.Activate(new(0,0));b.Tick(1,false,new(90,90),new(2,3),false);Assert.Equal(HuntState.Investigate,b.State);Assert.Equal(new Point(2,3),b.Target);b.Tick(1,false,new(9,9),null,true);Assert.Equal(HuntState.Search,b.State);}
    [Fact] public void PatrolDoesNotOverridePerceivedTargets()
    {
        var b=new HuntBrain();b.Activate(new(0,0));b.PatrolTo(new(16,0));Assert.Equal(new Point(16,0),b.Target);
        b.Tick(.1f,true,new(3,4),null,false);b.PatrolTo(new(80,80));Assert.Equal(new Point(3,4),b.Target);
    }
    [Fact] public void NewSoundDoesNotCountAsReachingTheOldTarget()
    {
        var b=new HuntBrain();b.Activate(new(0,0));
        b.Tick(.1f,false,new(90,90),new(40,0),true);
        Assert.Equal(HuntState.Investigate,b.State);Assert.Equal(new Point(40,0),b.Target);
    }
    [Fact] public void DirectorEnforcesRecoveryAndSafety()
    {
        var d=new HorrorDirector();d.Tick(30,false,100);Assert.False(d.CanEncounter(3,2,false,true,100,false));Assert.False(d.CanEncounter(8,7,true,true,100,false));Assert.False(d.CanEncounter(8,7,false,false,100,false));Assert.False(d.CanEncounter(8,7,false,true,20,false));
        Assert.True(d.CanEncounter(8,7,false,true,100,false));d.Begin(7);Assert.False(d.CanEncounter(8,8,false,true,100,false));d.End(8);d.Tick(25,false,100);Assert.False(d.CanEncounter(8,8,false,true,100,false));Assert.True(d.CanEncounter(9,9,false,true,100,false));
    }
    [Fact] public void CrawlingBurstsPauseAndNeverOutrunSprint()
    {
        var speeds=Enumerable.Range(0,1800).Select(i=>CrawlerMotion.Speed(HuntState.Chase,i/60f)).ToArray();
        Assert.Contains(0f,speeds);Assert.Contains(5.25f,speeds);Assert.All(speeds,s=>Assert.InRange(s,0,5.25f));
        Assert.InRange(speeds.Average(),3.3f,3.8f);
    }
    [Fact] public void DecorationRngDoesNotAlterTopology(){var a=MansionGenerator.Generate(81).Fingerprint();var rng=new SeedRandom(123);for(int i=0;i<900;i++)rng.Next();Assert.Equal(a,MansionGenerator.Generate(81).Fingerprint());}
}
