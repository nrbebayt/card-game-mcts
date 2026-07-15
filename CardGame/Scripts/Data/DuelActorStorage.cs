using System.Collections.Generic;

namespace MCTS.Scripts;

public class DuelActorStorage
{
    private static Stack<DuelActor> _duelActors = new Stack<DuelActor>();

    public static DuelActor PopCopy(DuelActor duelActorToCopy){
        if (_duelActors.Count > 0){
            DuelActor duelActor = _duelActors.Pop();
            duelActor.Enrich(duelActorToCopy);
            return duelActor;
        }

        return duelActorToCopy.Clone();
    }

    public static void Push(DuelActor DuelActor){
        _duelActors.Push(DuelActor);
    }
}