using System;
using System.Collections.Generic;
using System.Linq;

public class MCTSNode
{
    public BoardState _boardState;
    public int _visited = 0;
    public float _score = 0;
    public List<ActionContext> _untriedActions;
    public MCTSNode _parentNode;
    public List<MCTSNode> _childNodes = new();
    public ActionContext _actionContext;
    public bool _expansionCompleted => _untriedActions.Count == 0;
    public bool _isGameFinished => _boardState.IsGameFinished();
    private const float _constantUCT = 0.7f;
    
    public MCTSNode(BoardState boardState, MCTSNode parentNode = null, ActionContext actionContext = null){
        _boardState = boardState;
        _parentNode = parentNode;
        _actionContext = actionContext;
        _untriedActions = boardState._isPlayerTurn
        ? boardState._player.CreateListOfPossibleActions(boardState, true)
        : boardState._opponent.CreateListOfPossibleActions(boardState, true);
    }

    public MCTSNode SelectChild(){
        if (_childNodes.Count == 0){
            return null;
        }
        
        return _childNodes.OrderByDescending(CalculateUCT).First();
    }

    public double CalculateUCT(MCTSNode node){
        return (node._score / node._visited) + (_constantUCT * Math.Sqrt(4*Math.Log(_visited) / node._visited));
    }

    public MCTSNode AttachChild(ActionContext actionContext, BoardState boardState){
        MCTSNode node = new(boardState, this, actionContext);
        _childNodes.Add(node);
        _untriedActions.Remove(actionContext);
        return node;
    }

    public void ApplyResult(float result){
        _visited++;
        _score += result;
    }
}