using System.Collections;
using System.Collections.Generic;

public class BoardStateStorage
{
    private static Stack<BoardState> _boardStates = new Stack<BoardState>();

    public static BoardState PopCopy(BoardState boardStateToCopy){
        if (_boardStates.Count > 0){
            BoardState boardState = _boardStates.Pop();
            boardState.Enrich(boardStateToCopy);
            return boardState;
        }

        return new BoardState(boardStateToCopy);
    }

    public static void Push(BoardState boardState){
        _boardStates.Push(boardState);
    }
}