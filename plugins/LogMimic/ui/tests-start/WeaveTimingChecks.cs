using Oracle.Services;

internal static class WeaveTimingChecks
{
    private static void Check(bool value,string message) { if(!value) throw new Exception(message); }
    private static ReplayActionFeedback Sample(uint id,long request,long received,bool queued=false,float cast=0) =>
        new("sample",id,"Target",0,0,request,ConfirmedAt:0,ConfirmTick:received,NativeQueued:queued,CastSeconds:cast);

    public static void Run()
    {
        var timing=new ReplayWeaveTiming();
        Check(timing.Expected(36979)>=0.6f,"Unknown abilities never inherit UseAction's short temporary lock");
        var use=new ReplayConfirmedUse(36979,1,1260,0.6f);
        timing.Confirm(Sample(36979,1000,1260),use);
        Check(Math.Abs(timing.Expected(36979)-0.86f)<0.0001f && timing.Expected(36980)>=0.85f,
            "A real acknowledgement measures request delay plus native lock and protects unseen abilities too");
        var late=new ReplayNativeWindow(0.65f,0,0,false);
        Check(late.CanWeave(false,0.5f) && !late.CanWeave(false,timing.Expected(36979)),
            "Reproduce the late weave authorized by the old temporary 0.5-second sample");
        Check(new ReplayNativeWindow(1.5f,0,0,false).CanWeave(false,timing.Expected(36979)),
            "Enough time still permits an ordinary weave");
        Check(timing.ItemLockSeconds>=1.35f,"Optional items reserve their longer native lock plus the observed delay");

        foreach(var invalid in new[]{
            (Sample(36979,1000,1260,queued:true),use),
            (Sample(36979,1000,1260,cast:2.5f),use),
            (Sample(36979,1000,1260) with {ConfirmedAt=null},use),
            (Sample(36979,1000,1260),use with {Sequence=0}),
            (Sample(36979,1000,1260),use with {ActionId=36980}),
            (Sample(36979,1000,1260),use with {ReceivedAt=999}),
            (Sample(36979,1000,1260),use with {AnimationLock=float.NaN}),
            (Sample(36979,1000,1260),use with {AnimationLock=-1}),
            (Sample(36979,1000,10000),use with {ReceivedAt=10000})})
        {
            var before=timing.Expected(36979);
            timing.Confirm(invalid.Item1,invalid.Item2);
            Check(timing.Expected(36979)==before,"Queue wait, casts, unconfirmed/foreign and invalid events cannot contaminate weave timing");
        }
        timing.Confirm(Sample(36979,2000,2100),new(36979,2,2100,0.6f));
        Check(timing.Expected(36979)>0.8f,"A single faster reply does not discard a recently measured longer lock");
        var queuedTiming=new ReplayWeaveTiming();
        queuedTiming.Confirm(Sample(7411,1000,1400),new(7411,1,1400,0.6f));
        var queuedSample=Sample(7411,2000,2460,queued:true) with {QueueDelaySeconds=0.4f};
        for(var i=0;i<20;i++)queuedTiming.Confirm(queuedSample,new(7411,(uint)i+2,2460,0.6f));
        Check(queuedTiming.Expected(36979)<0.7f,
            "Known native queue wait is subtracted; fresh GCD confirmations recover from an old latency spike without needing a weave first");
        var inbox=new ReplayConfirmationQueue();
        inbox.Enqueue(36979,42,1260,0.6f);inbox.Enqueue(36979,42,1261,0.6f);
        Check(inbox.TryDequeueUse(out var received) && received.ReceivedAt==1260 && received.AnimationLock==0.6f
            && !inbox.TryDequeueUse(out _),"Packet timing survives framework delivery; multi-target duplicates count only once");

        var old=RunRotation(false);var current=RunRotation(true);
        Check(old.Drift>1000,"The previous prediction must reproduce growing GCD gaps after otherwise valid weaves");
        Check(current.Drift==0 && current.Weaves>0 && current.Confirmed==105,
            "Measured weaving protects all 35 normal/fast GCDs, still uses abilities, and genuinely confirms every source cue");
        Console.WriteLine($"Continuous MCH weaving simulation: old GCD drift {old.Drift}ms; measured timing {current.Drift}ms. Native observations, queue/cast guards and real confirmation checks passed.");
    }

    private static (int Drift,int Weaves,int Confirmed) RunRotation(bool measured)
    {
        // Normal 2.5s GCDs, a 1.5s overheat section, then normal GCDs again.
        // Native response delay is 260ms and its confirmed lock is 600ms.
        // UseAction initially exposes only 500ms, exactly the old predictor's input.
        var actions=new List<(string,uint,bool)>();
        var durations=new Dictionary<string,int>();
        for(var i=0;i<35;i++)
        {
            var fast=i is >=5 and <25;
            actions.Add(($"gcd-{i}",fast?7410u:7411u,true));durations[$"gcd-{i}"]=fast?1500:2500;
            actions.Add(($"weave-{i}-a",36979u,false));actions.Add(($"weave-{i}-b",36980u,false));
        }
        var queue=new ReplayAdaptiveQueue(actions);var feedback=new ReplayFeedbackLog();var timing=new ReplayWeaveTiming();
        var initialLocks=new Dictionary<uint,float>();
        var acks=new Queue<(string Cue,uint Action,uint Sequence,int At)>();
        var starts=new List<(string Cue,int At)>();
        ReplayAdaptiveStep? queued=null;uint sequence=0;int gcdReady=0,lockUntil=0,weaves=0;

        void Execute(ReplayAdaptiveStep step,int at)
        {
            sequence++;lockUntil=at+860;
            if(step.IsGcd) { gcdReady=at+durations[step.CueId];starts.Add((step.CueId,at)); }
            else weaves++;
            acks.Enqueue((step.CueId,step.ActionId,sequence,at+260));
        }
        for(var now=0;now<300000&&!queue.Finished;now+=10)
        {
            if(queued!=null && now>=gcdReady && now>=lockUntil) { Execute(queued,now);queued=null; }
            while(acks.TryPeek(out var next)&&next.At<=now)
            {
                acks.Dequeue();
                var step=queue.Confirm(next.Action);
                Check(step?.CueId==next.Cue,"Only the actual acknowledged source cue advances in the simulation");
                feedback.Confirmed(next.Cue,next.Action,now/1000f,next.At);
                timing.Confirm(feedback.LastConfirmed!,new(next.Action,next.Sequence,next.At,0.6f));
            }
            var window=new ReplayNativeWindow(Math.Max(0,gcdReady-now)/1000f,0,Math.Max(0,lockUntil-now)/1000f,
                queued!=null,queued?.ActionId??0,LastUsedSequence:sequence,QueuedActionType:queued!=null?1u:0);
            queue.Expire(now,window);
            queue.Dispatch(window,now,step=>
            {
                var nativeQueued=step.IsGcd&&gcdReady>now;
                var before=sequence;
                if(nativeQueued) queued=step;
                else { Execute(step,now);initialLocks[step.ActionId]=0.5f; }
                feedback.Requested(step.CueId,step.ActionId,"Target",0,now/1000f,now,nativeQueued,
                    queueDelaySeconds:window.GcdRemaining);
                return new(true,step.ActionId,NativeQueued:nativeQueued,BeforeUseSequence:before);
            },step=>measured?timing.Expected(step.ActionId):initialLocks.GetValueOrDefault(step.ActionId,0.6f));
        }
        Check(starts.Count==35&&queue.Finished,"Both schedulers must finish without silently discarding blocked records");
        var drift=0;
        for(var i=1;i<starts.Count;i++)drift+=Math.Max(0,starts[i].At-starts[i-1].At-durations[starts[i-1].Cue]);
        return(drift,weaves,queue.CompletedCount);
    }
}
