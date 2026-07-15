using Godot;
using System;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace MCTS.Scripts;

public class MCTSController
{
    private static Random _randomizer = new();
    private static double _time = Time.GetTicksMsec();
    
    public static async Task<ActionContext> FindBest(BoardState boardState, int simulations){
        MCTSNode rootNode = new(boardState);
            
        for (int i = 0; i < simulations; i++){
            MCTSNode node = Select(rootNode);
            if (node == null){
                continue;
            }
            
            if (Time.GetTicksMsec() - _time >= 30){
                await Task.Delay(1);
                _time = Time.GetTicksMsec();
            }
            float result = await Simulate(node);
            
            
            string path = "";
            MCTSNode temp = node;
            while (temp != null) {
                string name = temp._actionContext?._cardDataReference._cardName.ToString() + "|" + temp._actionContext?._actionType.ToString();
                path = name + " -> " + path;
                temp = temp._parentNode;
            }
            BackPropagate(node, result);
        }
        
        PrintMCTSStats(rootNode, simulations);
        
        if(rootNode._childNodes.Count == 0){
            return null;
        }

        MCTSNode bestChild = rootNode._childNodes[0];
        int maxVisited = bestChild._visited;
        
        for (int i = 1; i < rootNode._childNodes.Count; i++)
        {
            MCTSNode currentChild = rootNode._childNodes[i];
    
            if (currentChild._visited > maxVisited) {
                maxVisited = currentChild._visited;
                bestChild = currentChild;
            }
        }
        
        return bestChild._actionContext;
    }
    
    private static void PrintMCTSStats(MCTSNode root, int totalSimulations) {
        GD.Print("\n--- Find Best ---");
        GD.Print("Total Simulations: "+totalSimulations);
    
        var sortedChildren = root._childNodes.OrderByDescending(node => node._visited).ToList();

        foreach (var child in sortedChildren) {
            float winRate = (child._visited > 0) ? (child._score / child._visited) : 0;
            string cardName = child._actionContext?._cardDataReference._cardName.ToString();
            string actionName = child._actionContext?._actionType.ToString();
        
            GD.Print($"Card: {cardName.PadRight(20)} | Action: {actionName.PadRight(20)} | Visited: {child._visited.ToString().PadLeft(4)} | Winrate: {winRate:P2}");
        }
        
        GD.Print("Total child nodes visited: " + root._childNodes.Sum(c => c._visited));
    
        int depth = GetMaxDepth(root);
        GD.Print("Max depth: " + depth);
        GD.Print("----------------------\n");
    }


    private static MCTSNode Select(MCTSNode node){
        while (node != null && !node._isGameFinished){
            if (!node._expansionCompleted){
                return Expand(node);
            }
            
            if (node._childNodes.Count == 0) {
                return node; 
            }
            
            node = node.SelectChild();
        }

        return node;
    }

    private static MCTSNode Expand(MCTSNode node){
        ActionContext actionContext = node._untriedActions[_randomizer.Next(node._untriedActions.Count)];
        BoardState newState = new BoardState(node._boardState, false, true);
        newState.ExecuteAction(actionContext);
        return node.AttachChild(actionContext, newState);
    }
    
    private static async Task<float> Simulate(MCTSNode node){
        BoardState boardState = new BoardState(node._boardState, false, true);
        
        int turnCount = 0;
        while (!boardState.IsGameFinished()){
            if (turnCount > 100){
                break;
            }
            List<ActionContext> possibleActions = boardState._isPlayerTurn
                ? boardState._player.CreateListOfPossibleActions(boardState,true)
                : boardState._opponent.CreateListOfPossibleActions(boardState, true);

            if (possibleActions.Count == 0){
                boardState.ResetCreatures();
                boardState._turnPlayer.ResetMana();
                boardState.ChangeTurnPlayer();
                boardState._turnPlayer.Draw(true);
                continue;
            }
            
            ActionContext randomAction = possibleActions[_randomizer.Next(possibleActions.Count)];
            boardState.ExecuteAction(randomAction);
            turnCount++;
        }

        return boardState.CalculateResult();  
    }

    private static void BackPropagate(MCTSNode node, float result){
        while (node != null){
            node.ApplyResult(result);
            node = node._parentNode;
        }
    }
   
    private static int GetMaxDepth(MCTSNode node)
    {
        if (node._childNodes.Count == 0) return 0;
    
        int maxChildDepth = 0;
        foreach (var child in node._childNodes)
        {
            int depth = GetMaxDepth(child);
            if (depth > maxChildDepth) maxChildDepth = depth;
        }
        return 1 + maxChildDepth;
    }
}