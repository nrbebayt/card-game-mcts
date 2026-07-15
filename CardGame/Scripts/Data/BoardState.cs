using System;
using System.Linq;
using MCTS.Scripts;

public class BoardState
{
    public DuelActor _player; 
    public DuelActor _opponent; 
    public DuelActor _turnPlayer; 
    private DuelActor _turnOpponent; 
    public CardData [] _boardCards = new CardData[6];
    public bool _isPlayerTurn;
    public bool _isSimulating;
    public static BoardState _currentBoardState;

    //Initial BoardState. Call once
    public BoardState(DuelActor player, DuelActor opponent, bool isPlayerTurn, bool isSimulating = false){
        _player = player;
        _opponent = opponent;
        _isPlayerTurn = isPlayerTurn;
        _turnPlayer = _isPlayerTurn ? _player : _opponent;
        _turnOpponent = _isPlayerTurn ? _opponent : _player;
        _currentBoardState = this;
        _isSimulating = isSimulating;

        for (int i = 0; i < 6; i++){
            _boardCards[i] = player._deck.First();
            _boardCards[i]._isEmpty = true;
        }
    }

    public BoardState(BoardState boardState, bool changeTurn = false, bool isSimulating = false){
        _player = boardState._player.Clone();
        _opponent = boardState._opponent.Clone();
        _isPlayerTurn = changeTurn ? !boardState._isPlayerTurn : boardState._isPlayerTurn;
        _turnPlayer = _isPlayerTurn ? _player : _opponent;
        _turnOpponent = _isPlayerTurn ? _opponent : _player;
        _isSimulating = isSimulating;
        for (int i = 0; i < 6; i++){
            _boardCards[i] = boardState._boardCards[i]?.Clone();
        }
        _currentBoardState = this;
    }

    public void Enrich(BoardState boardStateToCopy){
        this._player = DuelActorStorage.PopCopy(boardStateToCopy._player);
        this._opponent = DuelActorStorage.PopCopy(boardStateToCopy._opponent);
        this._isPlayerTurn = boardStateToCopy._isPlayerTurn;
        this._turnPlayer = boardStateToCopy._turnPlayer;
        this._turnOpponent = boardStateToCopy._turnOpponent;
        this._isSimulating = boardStateToCopy._isSimulating;
        for (int i = 0; i < 6; i++){
            _boardCards[i] = boardStateToCopy._boardCards[i]?.Clone();
        }
        _currentBoardState = this;
    }

    public void ChangeTurnPlayer(){
        _isPlayerTurn = !_isPlayerTurn;
        _turnPlayer = _isPlayerTurn ? _player : _opponent;
    }

    public void HandleCreatureDied(int boardIndex){
        if (boardIndex < 3){
            _player._life--;
        }
        else{
            _opponent._life--;
        }
    }

    public bool IsGameFinished(){
        if (_player._life <=0 || _opponent._life <= 0){
            return true;
        }

        return false;
    }

    public float CalculateResult(){
        if (_turnPlayer._life <= 0 && _turnOpponent._life <= 0){
            return 0.5f;
        }
        if (_turnPlayer._life <= 0){
            return 0;
        }
        if (_turnOpponent._life <= 0){
            return 1;
        }

        return 0;
    }

    public void ExecuteAction(ActionContext actionContext){
        DuelActor turnPlayerInventory = _isPlayerTurn ? _player : _opponent;
        DuelActor opposingPlayerInventory = _isPlayerTurn ? _opponent : _player;

        turnPlayerInventory.ExecuteCardAction(this, actionContext._actionType, actionContext._cardDataReference, actionContext._target);
    }
    
    public void ResetCreatures(){
        int start = _isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            if (_boardCards[i]._isEmpty){
                continue;
            }
            _boardCards[i]._fieldEffectUsed = false;
            _boardCards[i]._health = Math.Clamp(_boardCards[i]._health, 0, _boardCards[i]._maxHealth);
            
            _boardCards[i]._turnHeal = 0;
            _boardCards[i]._turnDamage = 0;
        }
    }
  

    public bool IsBoardEmpty(bool checkOnlyForPlayer = false){
        int start = 0;
        int end = checkOnlyForPlayer ? 3 : 6;
        for (int i = start; i < end; i++){
            if (_boardCards[i] != null && _boardCards[i]._isEmpty == false){
                return false;
            }
        }
        return true;
    }
    
    public bool IsBoardFull(bool checkOnlyForPlayer = false){
        int start = 0;
        int end = checkOnlyForPlayer ? 3 : 6;
        for (int i = start; i < end; i++){
            if (_boardCards[i] == null || _boardCards[i]._isEmpty){
                return false;
            }
        }
        return true;
    }

    public ActionContext CreateMatchingActionContext(ActionContext actionContext){
        int start = _isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            if (_boardCards[i]._isEmpty){
                continue;
            }

            if (_boardCards[i]._id == actionContext._cardDataReference._id){
                actionContext._cardDataReference = _boardCards[i];
                return actionContext;
            }
        }

        for (int i = 0; i < _turnPlayer._hand.Count; i++){
            if (_turnPlayer._hand[i]._id == actionContext._cardDataReference._id){
                actionContext._cardDataReference = _turnPlayer._hand[i];
                return actionContext;
            }
        }

        return null;
    }

    public CardData GetMatchingCardData(CardData cardData){
        int start = _isPlayerTurn ? 0 : 3;
        for (int i = start; i < start + 3; i++){
            if (_boardCards[i]._isEmpty){
                continue;
            }

            if (_boardCards[i]._id == cardData._id){
                return _boardCards[i];
            }
        }

        for (int i = 0; i < _turnPlayer._hand.Count; i++){
            if (_turnPlayer._hand[i]._id == cardData._id){
                return _turnPlayer._hand[i];
            }
        }

        return null;
    }
}