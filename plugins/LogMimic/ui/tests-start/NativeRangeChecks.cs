using Oracle.Services;
using Dalamud.Game.ClientState.Objects.Types;
using Native = FFXIVClientStructs.FFXIV.Client.Game.ActionManager;

internal static class NativeRangeChecks
{
    private static void Check(bool value, string name) { if (!value) throw new Exception(name); }
    public static void Run()
    {
        Native.TargetAllowed=true; Native.RangeStatus=565; Native.RangeQueries=0;
        var target=new TestGameObject(1073762673,"Enuo");
        PluginServices.ObjectTable.LocalPlayer=new TestGameObject(999,"Player");
        var service=new LogMimicService();
        var nativeCalls=0;
        Check(service.RequestProductionInput("split",7411,target,()=>{nativeCalls++;return true;}),
            "Reported Enuo 565 must reach the real input path when the game accepts the same skill at the same position");
        Check(nativeCalls==1 && Native.RangeQueries==0 && !service.ProductionRejected("split",7411,target.GameObjectId),
            "The production target preflight no longer calls an auxiliary range veto");

        // Match the reported progress=33/381 and run Heated Split/Slug/Clean
        // through the production target check and actual input outcome tracker.
        var queue=new ReplayAdaptiveQueue(Enumerable.Range(0,381).Select(i=>($"event-{i}",(i%3) switch{0=>7411u,1=>7412u,_=>7413u},true)));
        var ready=new ReplayNativeWindow(0,0,0,false);
        for(var i=0;i<33;i++)
        {
            queue.Dispatch(ready,i,s=>new(true,s.ActionId));
            queue.Confirm(queue.PendingGcd!.ActualActionId);
        }
        var now=1000L;
        foreach(var id in new uint[]{7411,7412,7413})
        {
            Check(queue.NextGcd?.ActionId==id,"Recorded MCH combo stays in order");
            Check(queue.Dispatch(ready,now,s=>new(service.RequestProductionInput(s.CueId,s.ActionId,target,
                ()=>{nativeCalls++;return true;}),s.ActionId)),"Range hint 565 cannot block an accepted Split/Slug/Clean request");
            Check(queue.CompletedCount<36 && queue.PendingGcd!=null,"An accepted request still waits for its real confirmation");
            Check(!queue.Dispatch(ready,now+1,_=>throw new Exception("Duplicate native input")),"No duplicate request while awaiting use confirmation");
            Check(queue.Confirm(id)!=null,"Only a matching actual use advances the source cue");
            now+=2500;
        }
        Check(queue.CompletedCount==36 && queue.CooldownSkippedCount==0 && queue.ConditionSkippedCount==0,
            "Native range repair does not skip actions, restart the opener or invent confirmations");

        Native.RangeStatus=562; // A real range/LoS rejection still belongs to the game's input handler.
        Check(!service.RequestProductionInput("range-wait",7411,target,()=>false)
            && service.ProductionRejected("range-wait",7411,target.GameObjectId),"Keep waiting when the actual game rejects the request");
        var held=ReplayClockHoldPolicy.Decide(true,20,false,true,true,true,false,
            service.ProductionRejected("range-wait",7411,target.GameObjectId));
        Check(held.Hold && !held.BlockMainActions,"Actual rejection pauses the attack clock while allowing another native retry");
        service.RequestProductionInput("other-buff",2876,target,()=>true);
        Check(service.ProductionRejected("range-wait",7411,target.GameObjectId),"Another successful ability cannot erase the rejected attack's wait");
        Check(service.RequestProductionInput("range-wait",7411,target,()=>true)
            && !service.ProductionRejected("range-wait",7411,target.GameObjectId),"A later accepted native retry releases the same-record wait");
        Native.TargetAllowed=false;
        Check(!service.RequestProductionInput("invalid-target",7411,target,()=>throw new Exception("Invalid target input")),
            "Retain the native target-type check before submitting");
        Native.TargetAllowed=true;
        PluginServices.ObjectTable.LocalPlayer=null;
        Check(LogMimicService.CheckProductionTarget(7411,target)!=null,"A missing player cannot reach the native input call");
        PluginServices.ObjectTable.LocalPlayer=new TestGameObject(999,"Player");
        var input=new ReplayNativeInput(); input.Submit("reset",7411,1,()=>false);input.Reset();
        Check(!input.Rejected("reset",7411,1),"New fights clear previous native rejections");
        Console.WriteLine("Reported Enuo 565 production preflight, 33/381 MCH combo, native acceptance/rejection and real confirmations checks passed.");
    }
}
