using Godot;
using System;
using System.Collections.Generic;

public partial class CardDataParser : Node
{
    public static Dictionary<CardName, CardData> ParseCardDictionary(){
        Dictionary<CardName, CardData> cardDataDict = new();
        CardData cardData = new();
        
        for (int i = 0; i < AllCards._allCardObjects.Length; i++){
            object current = AllCards._allCardObjects[i];
            
            //Next CardName marks the end of the previous CardData-Object
            if (current is CardName && cardDataDict.Count > 0){
                cardData._id = i;
                FinishCardData(cardData);
            }
            
            if (current is CardName cardName){
                cardData = new();
                cardDataDict.Add(cardName, cardData);
                cardData._cardName = cardName;
            }
            
            if (current is PlayCost playCost){
                cardData._playCost = playCost._value;
            }
            
            if (current is string effectText){
                cardData._effectText = effectText;
            }
            
            if (current is Delegate effect){
                cardData._effect = effect;
            }
            
            if (current is EffectCost effectCost){
                cardData._fieldEffectCost = effectCost._value;
            }
            
            if (current is Health health){
                cardData._health = health._value;
                cardData._maxHealth = health._value;
                cardData._cardType = CardType.Creature;
            }
        }

        cardData._id = AllCards._allCardObjects.Length-1;
        FinishCardData(cardData);

        return cardDataDict;
    }

    private static void FinishCardData(CardData cardData){
        cardData._handActionType = DetermineHandActionType(cardData);
        cardData._fieldActionType = DetermineFieldActionType(cardData);
    }
    
    private static ActionType DetermineHandActionType(CardData cardData){
        if (cardData._cardType == CardType.Creature){
            return ActionType.PlayFromHand;
        }
        
        if (cardData._cardType == CardType.Spell){
            ActionType actionType = cardData._effect is Action<int> ? ActionType.PlayFromHandTarget : ActionType.PlayFromHand;
            return actionType;
        }

        return ActionType.None;
    }
    
    private static ActionType DetermineFieldActionType(CardData cardData){
        ActionType actionType = cardData._effect is Action<int> ? ActionType.ActivateFieldEffectTarget : ActionType.ActivateFieldEffect;
        
        return actionType;
    }
}
