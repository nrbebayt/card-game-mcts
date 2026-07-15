using Godot;
using System;
using System.Collections.Generic;
public partial class CardData : Node

{
    public int _id;
    public CardName _cardName;
    public CardType _cardType;
    public ActionType _handActionType;
    public ActionType _fieldActionType;
    public string _effectText;
    public Delegate _effect;
    public int _playCost;
    public int _fieldEffectCost;
    public int _maxHealth;
    public int _health;
    
    public int _turnDamage;
    public int _turnHeal;
    public bool _fieldEffectUsed;
    public bool _isEmpty = false;
    
    public List<CardData> _owningList;
    public int _boardIndex;
    public Card3D _card3D;

    public CardData(){
        
    }
    
    public CardData(CardName cardName, string effectText, Delegate effect, int playCost, int fieldEffectCost, Vector2I offset){
        _cardName = cardName;
        _effectText = effectText;
        _effect = effect;
        _playCost = playCost;
        _fieldEffectCost = fieldEffectCost;
    }

    public void Enrich(CardData cardData){
        this._cardName = cardData._cardName;
        this._cardType = cardData._cardType;
        this._handActionType = cardData._handActionType;
        this._fieldActionType = cardData._fieldActionType;
        this._effectText = cardData._effectText;
        this._effect = cardData._effect;
        this._playCost = cardData._playCost;
        this._fieldEffectCost = cardData._fieldEffectCost;
        this._health = cardData._health;
        this._maxHealth = cardData._maxHealth;
        this._owningList = cardData._owningList;
        this._fieldEffectUsed = cardData._fieldEffectUsed;
        this._card3D = cardData._card3D;
        this._boardIndex = cardData._boardIndex;
        this._isEmpty = cardData._isEmpty;
        this._id = cardData._id;
    }

    public CardData Clone(){
        CardData clonedCardData = new();
        clonedCardData._cardName = _cardName;
        clonedCardData._cardType = _cardType;
        clonedCardData._handActionType =  _handActionType;
        clonedCardData._fieldActionType =  _fieldActionType;
        clonedCardData._effectText = _effectText;
        clonedCardData._effect = _effect;
        clonedCardData._playCost = _playCost;
        clonedCardData._fieldEffectCost = _fieldEffectCost;
        clonedCardData._health = _health;
        clonedCardData._maxHealth = _maxHealth;
        clonedCardData._owningList = _owningList;
        clonedCardData._fieldEffectUsed = _fieldEffectUsed;
        clonedCardData._card3D = _card3D;
        clonedCardData._boardIndex = _boardIndex;
        clonedCardData._isEmpty = _isEmpty;
        clonedCardData._id = _id;
        
        return clonedCardData;
    }
    
    public void MoveCardToOtherList(List<CardData> to){
        if (_owningList != null){
            _owningList.Remove(this);
        }
        to.Add(this);
        _owningList = to;  
    }
    
    public static CardData GetTarget(int targetIndex){
        return BoardState._currentBoardState._boardCards[targetIndex];
    }
    
    public void DealDamage(int damage){
        if (_isEmpty){
            return;
        }
        _turnDamage = damage;
        _health = Mathf.Clamp(_health - damage, 0, _maxHealth);
        if (_health <= 0){
            BoardState._currentBoardState._boardCards[_boardIndex]._isEmpty = true;
            BoardState._currentBoardState.HandleCreatureDied(_boardIndex);
        }
    }
    
    public void Heal(int health){
        if (_isEmpty){
            return;
        }
        _turnHeal = health;
        _health = Math.Clamp(_health + health, 0, _maxHealth);
    }
    
    public static void HealTurnPlayerCreatures(int amount){
        int start = BoardState._currentBoardState._isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            BoardState._currentBoardState._boardCards[i]?.Heal(amount);
        }
    }

    public static void Draw(int amount){
        for (int i = 0; i < amount; i++){
            if (BoardState._currentBoardState._turnPlayer._deck.Count > 0){
                BoardState._currentBoardState._turnPlayer.Draw(BoardState._currentBoardState._isSimulating);
            }
        }
    }
    
    
    public static void DealDamageTurnPlayerCreatures(int amount){
        int start = BoardState._currentBoardState._isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            BoardState._currentBoardState._boardCards[i]?.DealDamage(amount);
        }
    }
    
    public static void DealDamageOpponentCreatures(int amount){
        int start = !BoardState._currentBoardState._isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            BoardState._currentBoardState._boardCards[i]?.DealDamage(amount);
        }
    }
    
    public static bool CheckDiff(CardData oldCard, CardData newCard){
        if (oldCard == null && newCard == null){
            return false;
        }
        if (oldCard == null){
            return true;
        }
        if (newCard == null){
            return true;
        }
        if (oldCard._fieldEffectCost != newCard._fieldEffectCost){
            return true;
        }
        if (oldCard._effect != newCard._effect){
            return true;
        }
        if (oldCard._playCost != newCard._playCost){
            return true;
        }
        if (oldCard._owningList != newCard._owningList){
            return true;
        }
        
        return false;
    }
    
    public static PlayCost PlayCost(int value){
        PlayCost cost = new();
        cost._value = value;

        return cost;
    }
    
    public static EffectCost EffectCost(int value){
        EffectCost cost = new();
        cost._value = value;

        return cost;
    }
    
    public static Health Health(int value){
        Health health = new();
        health._value = value;

        return health;
    }
}

public class EffectCost
{
    public int _value = 0;
}

public class PlayCost
{
    public int _value = 0;
}

public class Health
{
    public int _value;
}
