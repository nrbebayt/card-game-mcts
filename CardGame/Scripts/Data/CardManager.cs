using Godot;
using System;
using System.Collections.Generic;

public partial class CardManager : Node
{
    public static Dictionary<CardName, CardData> _cardDataDict = CardDataParser.ParseCardDictionary();
    public static DuelActor _player;
    public static DuelActor _opponent;
    public static CardManager Instance = new();

    private CardManager(){
        if (Engine.IsEditorHint()) return;
        _player = new();
        _player.SetupDeck();
        _player._duelActor3D = CardBattle.Instance._playerDuelActor3D;
        _opponent = new();
        _opponent.SetupDeck();
        _opponent._duelActor3D = CardBattle.Instance._opponentDuelActor3D;
        CardBattle.Instance._playerDuelActor3D.SetupDeck();
        CardBattle.Instance._opponentDuelActor3D.SetupDeck(CardBattle.Instance._opponentGoFirst);
        
        new BoardState(_player, _opponent, true);
    }
}
