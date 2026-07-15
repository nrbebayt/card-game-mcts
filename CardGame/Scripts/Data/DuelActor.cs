using System;
using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;
using MCTS.Scripts;
using static ExtensionMethods;

public partial class DuelActor : Node
{
    public List<CardData> _deck = new();
    public List<CardData> _hand = new();    
    public int _mana = 3;
    public int _life = 3;
    public DuelActor3D _duelActor3D;

    public DuelActor(){

    }
    
    public DuelActor(DuelActor duelActorToCopy){
        DuelActor duelActor = new();
        duelActor._mana = duelActorToCopy._mana;
        duelActor._life = duelActorToCopy._life;
    }

    public void Enrich(DuelActor duelActorToCopy){
        DuelActor duelActor = new();
        
        foreach (var card in _deck){
            card.Clone().MoveCardToOtherList(duelActorToCopy._deck);
        }
        foreach (var card in _hand){
            card.Clone().MoveCardToOtherList(duelActorToCopy._hand);
        }
        
        duelActor._mana = duelActorToCopy._mana;
        duelActor._life = duelActorToCopy._life;
    }

    public void SetupDeck(){
        foreach (CardData cardData in CardManager._cardDataDict.Values){
            CardData clonedCardData = cardData.Clone();
            clonedCardData.MoveCardToOtherList(_deck);
        }
        
        Random random = new Random();
        int n = _deck.Count;
        while (n > 1) {
            n--;
            int k = random.Next(n + 1);
            (_deck[k], _deck[n]) = (_deck[n], _deck[k]);
        }
    }

    public void Draw(bool simulating = false){
        if (_deck.Count == 0){
            return;
        }
        _deck[^1].MoveCardToOtherList(_hand);
        if (!simulating){
            _duelActor3D._deck3D._cards[^1].MoveCardToOtherList(_duelActor3D._hand3D._cards);
        }
    }
    
    public void Draw(int amount){
        for (int i = 0; i < amount; i++){
            _deck[^1].MoveCardToOtherList(_hand);
        }
    }
    
    public DuelActor Clone(){
        DuelActor clonedInventory = new();
        foreach (var card in _deck){
            card.Clone().MoveCardToOtherList(clonedInventory._deck);
        }
        foreach (var card in _hand){
            card.Clone().MoveCardToOtherList(clonedInventory._hand);
        }

        clonedInventory._mana = _mana;
        clonedInventory._life = _life;
        clonedInventory._duelActor3D = _duelActor3D;
        
        return clonedInventory;
    }
    
    public ActionContext ExecuteRandomPossibleAction(BoardState boardState, List<ActionContext> possibleActions){
        if (possibleActions.Count == 0){
            return null;
        }
        
        RandomNumberGenerator randomNumberGenerator = new RandomNumberGenerator();
        int randomNumber = randomNumberGenerator.RandiRange(0, possibleActions.Count-1);
        
        ActionContext actionContext = possibleActions[randomNumber];
        CardData card = actionContext._cardDataReference;

        ExecuteCardAction(boardState, actionContext._actionType, card, actionContext._target);

        return actionContext;
    }
    
    public async Task<ActionContext> ExecuteBestPossibleAction(BoardState boardState, List<ActionContext> possibleActions){
        if (possibleActions.Count == 0){
            return null;
        }
        
        Control textLabel = Util.Instantiate<Control>("res://CardGame/Assets/Misc/CardLabel.tscn");
        CardBattle.Instance.AddChild(textLabel);
        (textLabel.GetChild(0).GetChild(0) as RichTextLabel).Text = "Thinking...";
        textLabel.GlobalPosition = new Vector2(800, 400);
        ActionContext actionContext = await MCTSController.FindBest(new BoardState(boardState), 2000);
        textLabel.QueueFree();
        CardData card = actionContext._cardDataReference;

        BoardState._currentBoardState = boardState;
        
        ExecuteCardAction(boardState, actionContext._actionType, boardState.GetMatchingCardData(card), actionContext._target);

        return actionContext;
    }

    public void RemoveHandCard(CardData card){
        for (int i = 0; i < _hand.Count; i++){
            if (_hand[i]._id == card._id){
                _hand.RemoveAt(i);
            }
        }
    }
    
    public void ExecuteCardAction(BoardState boardState, ActionType actionType, CardData card, int target = -1){
        if (actionType == ActionType.PlayFromHand && card._cardType == CardType.Creature){
            _mana -= card._playCost;
            boardState._boardCards[target] = card;
            card._boardIndex = target;
            boardState._turnPlayer.RemoveHandCard(card);
            card._owningList = null;
        }
        else if (card._cardType == CardType.Spell){
            _mana -= card._playCost;
            card._effect.SafeInvoke();
            RemoveHandCard(card);
        }
        else if (actionType == ActionType.ActivateFieldEffect){
            _mana -= card._fieldEffectCost;
            card._fieldEffectUsed = true;
            card._effect.SafeInvoke();
        }
        else if (actionType == ActionType.ActivateFieldEffectTarget){
            card._fieldEffectUsed = true;
            _mana -= card._fieldEffectCost;
            card._effect.SafeInvoke(target);
        }
        
    }
    
    public void ResetMana(){
        _mana = 3;
    }

    public List<ActionContext> CreateListOfPossibleActions(BoardState boardState, bool isSimulating = false){
        List<ActionContext> actionContexts = new();
        
        int fieldOffset = boardState._isPlayerTurn ? 0 : 3;
        
        foreach (var card in _hand){
            if (card._playCost > _mana){
                continue;
            }
            
            if (card._handActionType == ActionType.PlayFromHand){
                int target = -1;

                if (card._cardType == CardType.Spell){
                    
                }
                else if (boardState._boardCards[fieldOffset + 0]._isEmpty){
                    target = fieldOffset + 0;
                }
                else if (boardState._boardCards[fieldOffset + 1]._isEmpty){
                    target = fieldOffset + 1;
                }
                else if (boardState._boardCards[fieldOffset + 2]._isEmpty){
                    target = fieldOffset + 2;
                }
                else{
                    continue;
                }
                ActionContext actionContext = new(){
                    _actionType = ActionType.PlayFromHand,
                    _cardDataReference = isSimulating ? card.Clone() : card,
                    _target = target
                };
                actionContexts.Add(actionContext);
                
                continue;
            }
            
            for (int i = 0; i < 6; i++){
                if (boardState._boardCards[i] == null || boardState._boardCards[i]._isEmpty){
                    continue;
                }
                ActionContext actionContextWithTarget = new(){
                    _actionType = ActionType.PlayFromHandTarget,
                    _cardDataReference = isSimulating ? card.Clone() : card,
                    _target = i
                };
                actionContexts.Add(actionContextWithTarget);
            }
        }
        
        for (int i = fieldOffset; i < fieldOffset + 3; i++){
            CardData card = boardState._boardCards[i];
            if(card == null || card._isEmpty) continue;
            if (card._fieldEffectUsed || card._fieldEffectCost > _mana){
                continue;
            }
            
            if (card._fieldActionType == ActionType.ActivateFieldEffect){
                ActionContext actionContext = new(){
                    _actionType = ActionType.ActivateFieldEffect,
                    _cardDataReference = isSimulating ? card.Clone() : card
                };
                actionContexts.Add(actionContext);
                
                continue;
            }
        
            for (int j = 0; j < 6; j++){
                if (boardState._boardCards[j] == null || boardState._boardCards[j]._isEmpty){
                    continue;
                }
                ActionContext actionContextWithTarget = new(){
                    _actionType = ActionType.ActivateFieldEffectTarget,
                    _cardDataReference = isSimulating ? card.Clone() : card,
                    _target = j
                };
                actionContexts.Add(actionContextWithTarget);
            }
        }
        
        return actionContexts;
    }
}
