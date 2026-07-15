using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class DuelActor3D : Node3D
{
    [Export] public Deck3D _deck3D;
    [Export] public Hand3D _hand3D;
    [Export] public RichTextLabel _manaLabel;
    [Export] public RichTextLabel _lifeLabel;
    
    public async void SetupDeck(bool goFirst = false){
        DuelActor duelActor = Name == "PlayerDuelActor3D" 
            ? CardManager._player 
            : CardManager._opponent;
        
        _deck3D.SetupCards(duelActor._deck);

        int cardsToDraw = goFirst ? 3 : 4;
        for (int i = 0; i < cardsToDraw; i++){
            duelActor.Draw();
            await Task.Delay(100);
        }
        
        BoardState._currentBoardState._player._duelActor3D.ApplyPlayableGlow();
    }

    public virtual void SyncManaVisuals(DuelActor duelActor){
        _manaLabel.Text = 
            "[color=#00fbff]Mana: " + duelActor._mana+ "[/color]";
    }
    
    public virtual void SyncHealthVisuals(DuelActor duelActor){
        _lifeLabel.Text =
            "[color=#40f960]Life: " + duelActor._life + "[/color]";
    }

    public void ApplyPlayableGlow(){
        DuelActor duelActor = BoardState._currentBoardState._player;
        
        foreach (var card in duelActor._hand){
            ShaderMaterial material = card._card3D._viewportTexture.MaterialOverride as ShaderMaterial;
            bool enabled = 
                card._playCost <= duelActor._mana && 
                !(card._cardType == CardType.Creature && BoardState._currentBoardState.IsBoardFull(true)) &&
                !(card._cardType == CardType.Spell && card._effect.GetType() == typeof(Action<int>) && BoardState._currentBoardState.IsBoardEmpty());
            material.SetShaderParameter("enabled", enabled);
        }
        
        for (int i = 0; i < 3; i++){
            CardData card = BoardState._currentBoardState._boardCards[i];
            if(card == null || card._isEmpty) continue;
            ShaderMaterial material = card._card3D._viewportTexture.MaterialOverride as ShaderMaterial;
            bool enabled = card._fieldEffectCost <= duelActor._mana && CardBattle.Instance._playerZones[i]._currentCard?._cardData._fieldEffectUsed == false;
            material.SetShaderParameter("enabled", enabled);
        }
    }
    
    public void HidePlayableGlow(){
        DuelActor duelActor = BoardState._currentBoardState._player;
        
        foreach (var card in duelActor._hand){
            ShaderMaterial material = card._card3D._viewportTexture.MaterialOverride as ShaderMaterial;
            material.SetShaderParameter("enabled", false);
        }
        for (int i = 0; i < 3; i++){
            CardData card = BoardState._currentBoardState._boardCards[i];
            if(card == null) continue;
            ShaderMaterial material = card._card3D._viewportTexture.MaterialOverride as ShaderMaterial;
            material.SetShaderParameter("enabled", false);
        }
    }
}
