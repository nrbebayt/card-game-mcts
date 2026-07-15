using System.Collections.Generic;

namespace MCTS.Scripts;

public class CardDataStorage
{
    private static Stack<CardData> _boardStates = new Stack<CardData>();

    public static CardData PopCopy(CardData cardDataToCopy){
        if (_boardStates.Count > 0){
            CardData cardData = _boardStates.Pop();
            cardData.Enrich(cardDataToCopy);
            return cardData;
        }

        return cardDataToCopy.Clone();
    }

    public static void Push(CardData boardState){
        _boardStates.Push(boardState);
    }
}