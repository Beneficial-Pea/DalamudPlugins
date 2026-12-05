using Oracle.Services;

internal static class ManualPauseChecks
{
    private sealed record Row(float Remaining);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    public static void Run()
    {
        var queue = new ReplayAdaptiveQueue(new[]{("split",7411u,true),("weave",36979u,false),("slug",7412u,true),("clean",7413u,true)});
        queue.Dispatch(new(0,0,0,false),0,s=>new(true,s.ActionId)); queue.Confirm(7411);
        var view = ReplayTimelineProjection.Build(queue,new(1.49f,0,0,false),_=>new(2.5f))
            .ToDictionary(p=>p.CueId,p=>(Row?)new Row(p.RemainingSeconds));
        var pause = new ReplayManualPause<Row>();
        pause.Pause(25.13f,view);
        var frozen = pause.Upcoming!.ToDictionary(p=>p.Key,p=>p.Value);
        // The native cooldown and actual encounter keep moving during OFF.
        // The utility event would previously have disappeared after 5 seconds.
        for(var encounter=26;encounter<90;encounter++)
        {
            Check(Math.Abs(pause.Elapsed(encounter)-25.13f)<0.0001f,"OFF freezes timed utility rather than expiring it with encounter time");
            Check(pause.Upcoming!.OrderBy(p=>p.Key).SequenceEqual(frozen.OrderBy(p=>p.Key)),
                "Neither GCD nor ability rows move while native cooldowns finish during OFF");
            Check(queue.CompletedCount==1 && queue.CooldownSkippedCount==0 && queue.ConditionSkippedCount==0,
                "Pause does not consume, skip or confirm any unrequested source action");
        }
        view["weave"]=new Row(999);
        Check(pause.Upcoming!["weave"]==frozen["weave"],"The frozen view owns a dictionary snapshot");
        pause.Pause(88,view);
        pause.Resume(90);
        Check(Math.Abs(pause.Elapsed(90)-25.13f)<0.0001f && pause.Upcoming==null,
            "Repeated OFF is idempotent; ON continues the same utility time");
        const float utilityDue=25.7f;
        Check(pause.Elapsed(90)<utilityDue && pause.Elapsed(91)>=utilityDue && pause.Elapsed(91)<utilityDue+5,
            "A pending utility remains due after its remaining delay, not expired by the pause");
        Check(queue.Dispatch(new(0,0,0,false),90000,s=>new(true,s.ActionId)) && queue.PendingGcd?.Step.CueId=="slug",
            "Resume uses the same waiting GCD with the now-ready native cooldown");

        var sentView=new Dictionary<string,Row?> { ["slug"]=new(0),["weave"]=new(0.6f),["excluded"]=null };
        pause.Pause(91,sentView);
        Check(queue.Confirm(7412)?.CueId=="slug","An already-sent action may genuinely confirm after OFF");
        pause.Complete("slug");
        Check(pause.Upcoming!["slug"]==null && pause.Upcoming["weave"]!.Remaining==0.6f,
            "A real late acknowledgement removes only its own frozen row");
        pause.Resume(121);
        Check(queue.NextGcd?.CueId=="clean" && Math.Abs(pause.Elapsed(122)-27.13f)<0.0002f,
            "Repeated OFF/ON accumulates pause time without restarting or losing the real confirmation");
        pause.Pause(123,null);
        var held=pause.Elapsed(123);
        Check(pause.Elapsed(900)==held,"Encounter re-anchors during OFF cannot move the held utility clock");
        pause.Resume(900);
        Check(pause.Elapsed(900)==held,"Resuming after a real encounter re-anchor does not jump replay utility time");
        pause.Reset();
        Check(!pause.IsPaused && pause.Elapsed(0)==0 && pause.Elapsed(38)==38,
            "A fresh fight clears offsets; ordinary targetless downtime still advances preparation time");
        pause.Pause(float.NaN,null);
        Check(!pause.IsPaused,"Invalid clock data cannot enter a corrupted pause");

        foreach(var continuous in new[]{true,false})
        {
            var eligible=ReplayClockHoldPolicy.EligibleForHold(true,continuous,true);
            Check(ReplayClockHoldPolicy.Decide(eligible,20,true,true,true,true,false,false).Hold,
                "Manual OFF freezes the attack clock in both continuation and phase modes");
            Check(!ReplayClockHoldPolicy.Decide(eligible,-15,true,true,true,true,false,false).Hold,
                "OFF before zero cancels arming without stopping the actual countdown");
        }
        Check(!ReplayClockHoldPolicy.EligibleForHold(true,false,false)
            && !ReplayClockHoldPolicy.EligibleForHold(false,true,true),
            "Natural phase sync, previews and non-replay contexts retain their original clock behavior");

        var request=new ReplayQueuedRequest("slug",7412,9001,50,2600);
        var owned=new ReplayNativeWindow(0.2f,0,0,true,7412,LastUsedSequence:50,QueuedTargetId:9001,QueuedActionType:1);
        Check(ReplayQueuedTargetRecovery.CanCancelForPause(request,owned),"OFF can cancel only its captured unsent action queue");
        foreach(var other in new[]{owned with {QueuedActionId=7413},owned with {QueuedTargetId=9002},
            owned with {QueuedActionType=2},owned with {LastUsedSequence=51},owned with {ActionQueued=false},
            owned with {CastingActionId=7412,CastRemaining=1},owned with {CastRemaining=float.NaN}})
            Check(!ReplayQueuedTargetRecovery.CanCancelForPause(request,other),
                "OFF leaves foreign/replaced/sent/casting or uncertain native input untouched");
        var cancelled=new ReplayAdaptiveQueue(new[]{("slug",7412u,true),("clean",7413u,true)});
        cancelled.Dispatch(new(0.2f,0,0,false),0,s=>new(true,s.ActionId,NativeQueued:true,BeforeUseSequence:50));
        cancelled.CancelPending(request.CueId);
        Check(cancelled.CompletedCount==0 && cancelled.NextGcd?.CueId=="slug",
            "Cancelling an owned unsent input retains the exact source cue for ON");
        Check(cancelled.Dispatch(new(0,0,0,false),60000,s=>new(true,s.ActionId)) && cancelled.Confirm(7412)?.CueId=="slug",
            "Resume after a long OFF retries and genuinely confirms the retained action");
        Console.WriteLine("Manual OFF/ON frozen GCD/ability views, timed utilities, late confirmations, countdown/phase policies and owned queue cancellation checks passed.");
    }
}
