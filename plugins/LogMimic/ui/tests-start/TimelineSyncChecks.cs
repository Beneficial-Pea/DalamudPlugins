using Oracle.Services;

internal static class TimelineSyncChecks
{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static readonly ReplayNativeWindow Ready = new(0, 0, 0, false);
    private static ReplayTimelineTiming Timing(ReplayAdaptiveStep step) => new(2.5f);
    public static void Run()
    {
        // Reproduce a missed/refused ready GCD after many GCDs have released
        // older abilities. They must not keep taking its idle input window.
        var queue = new ReplayAdaptiveQueue(new[] {
            ("split",7411u,true), ("old-weave",36979u,false),
            ("slug",7412u,true), ("clean",7413u,true)
        });
        queue.Dispatch(Ready, 0, s => new(true,s.ActionId)); queue.Confirm(7411);
        for (var tick = 0; tick < 20; tick++)
        {
            var tried = new List<string>();
            Check(!queue.Dispatch(Ready, tick * 40, s => { tried.Add(s.CueId); return new(!s.IsGcd,s.ActionId); }),
                "A refused GCD must not be replaced by an idle ability");
            Check(tried.SequenceEqual(new[]{"slug"}) && queue.CompletedCount == 1,
                "Retry the exact waiting GCD without draining/skipping into an ability-only rotation");
        }
        Check(queue.Dispatch(Ready, 1000, s => new(true,s.ActionId)) && queue.PendingGcd?.Step.CueId == "slug",
            "The same GCD resumes automatically as soon as native input succeeds");
        Check(!queue.Dispatch(Ready, 1001, _ => throw new Exception("Idle ability overtook unconfirmed GCD")),
            "No idle weave while the requested GCD is awaiting its actual acknowledgement");
        var pending = ReplayTimelineProjection.Build(queue, Ready, Timing);
        Check(pending[0].CueId == "slug" && pending[0].PendingActionId == 7412,
            "The overlay retains the actual requested source cue while confirmation is delayed");
        queue.Confirm(7412);
        var after = ReplayTimelineProjection.Build(queue, new(1.49f,0,0,false), Timing);
        Check(!after.Any(p => p.CueId == "slug") && after.Single(p => p.CueId == "clean").RemainingSeconds == 1.49f,
            "Confirmation removes the exact displayed cue; next GCD uses live remaining recast");
        Check(queue.Dispatch(new(1.49f,0,0,false), 1100, s => new(true,s.ActionId))
            && queue.PendingOgcd?.Step.CueId == "old-weave",
            "Older abilities can still weave safely while the GCD is cooling down");

        var preparation = new ReplayAdaptiveQueue(new[] {
            ("split",7411u,true), ("hypercharge",17209u,false), ("blast",7410u,true)
        });
        preparation.Dispatch(Ready,0,s=>new(true,s.ActionId)); preparation.Confirm(7411);
        Check(preparation.Dispatch(Ready,1,s => s.IsGcd ? new(false,NeedsPreparation:true) : new(true,s.ActionId))
            && preparation.PendingOgcd?.Step.CueId == "hypercharge",
            "A genuinely missing gauge requirement still permits the ability needed to unlock the GCD");
        preparation.Confirm(17209);
        Check(preparation.Dispatch(Ready,2,s=>new(true,s.ActionId)) && preparation.Confirm(7410)?.CueId == "blast",
            "A preparation exception returns to the waiting GCD instead of losing its place");

        var leading = new ReplayAdaptiveQueue(new[]{("buff",1u,false),("gcd",2u,true)});
        var lead = ReplayTimelineProjection.Build(leading,Ready,Timing);
        Check(lead[0].CueId == "buff" && lead[1].CueId == "gcd" && lead[1].RemainingSeconds >= 0.6f,
            "Opening buffs retain their actual leading priority in the displayed forecast");

        // Let the source timestamps be 0, 2.5, 5, ... . Local 1.5s and 3s
        // recasts deliberately drift far away from that original log. Neither
        // source time nor a highlight timeout can consume these pending rows.
        foreach (var localGcd in new[]{1.5f,3f})
        {
            var rotation = new ReplayAdaptiveQueue(Enumerable.Range(0,80).Select(i=>($"gcd-{i}",7411u,true)));
            for(var i=0;i<60;i++)
            {
                var forecast = ReplayTimelineProjection.Build(rotation,new(0.25f,0,0,false),_=>new(localGcd));
                Check(forecast[0].CueId == $"gcd-{i}" && forecast[0].RemainingSeconds == 0.25f,
                    "Faster/slower GCDs always show the live head rather than a recorded-time head");
                Check(Math.Abs(forecast[1].RemainingSeconds - (0.25f + localGcd)) < 0.0001f,
                    "Future GCD positions follow local cadence on both sides of the original log");
                for(var pause=0;pause<5;pause++)
                    Check(ReplayTimelineProjection.Build(rotation,Ready,_=>new(localGcd))[0].CueId == $"gcd-{i}",
                        "An extended targetless/blocked wait never expires the displayed unconsumed skill");
                rotation.Dispatch(Ready,i*3000,s=>new(true,s.ActionId));
                Check(ReplayTimelineProjection.Build(rotation,new(0,0,0,true,QueuedActionId:7411),Timing)[0].CueId == $"gcd-{i}",
                    "Accepting a request alone must not remove the row");
                Check(rotation.Confirm(7411)?.CueId == $"gcd-{i}","Advance only on the real confirmed action");
            }
        }
        var phases = new ReplayAdaptiveQueue(new[]{("old",1u,true,0),("future",2u,true,1)});
        Check(ReplayTimelineProjection.Build(phases,Ready,Timing).All(p=>p.CueId!="future"),
            "A closed phase must not fall back to its original time on the overlay");
        phases.ReleasePhase(1,true);
        Check(ReplayTimelineProjection.Build(phases,Ready,Timing)[0].CueId=="future",
            "A real phase release removes discarded cues and displays the new queue head");
        Check(ReplayTimelineProjection.Build(phases,Ready,Timing,15)[0].RemainingSeconds==15,
            "An armed pre-zero countdown does not display an action as already due");
        var skipped = new ReplayAdaptiveQueue(new[]{("cooling",1u,true),("usable",2u,true)});
        skipped.Dispatch(Ready,0,s=>s.CueId=="cooling" ? new(false,SkipCooldown:true) : new(true,36978));
        var skipView = ReplayTimelineProjection.Build(skipped,Ready,Timing);
        Check(skipView.Count==1 && skipView[0].CueId=="usable" && skipView[0].PendingActionId==36978,
            "Skipped rows stay hidden and an adjusted actual request keeps its source cue identity");
        skipped.Expire(10000,Ready);
        Check(ReplayTimelineProjection.Build(skipped,Ready,Timing)[0].CueId=="usable" && skipped.CompletedCount==1,
            "A timed-out request remains on the display for retry, without fake confirmation");
        Console.WriteLine("Live overlay timing at faster/slower GCDs, held/queued cues, phase gates and ready-GCD priority regressions passed.");
    }
}
