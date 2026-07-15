using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class Deck3D : Node3D
{
    public List<Card3D> _cards = new();
    
    public override void _Ready(){
        foreach (var child in _cards){
            if (child is Card3D card3D){
                card3D._protrudingSprite.Hide();
            }
        }
    }

    public void SetupCards(List<CardData> cardDataList){
        foreach (CardData cardData in cardDataList){
            Card3D card3D = Util.Instantiate<Card3D>("res://CardGame/Scenes/Card3D.tscn");
            Resource resource = ResourceLoader.Load("res://CardGame/Assets/CreatureArtFull/" + cardData._cardName+ ".png");
            card3D._card2D._cardArt.Texture = (Texture2D)resource;
            ((StandardMaterial3D)card3D._protrudingSprite._creatureSprite3D.DrawPass1.SurfaceGetMaterial(0)).AlbedoTexture = (Texture2D)resource;
            _cards.Add(card3D);
            Callable.From(() => (Owner).AddChild(card3D)).CallDeferred();
            card3D._owningList = _cards;
            card3D._currentDisplayHealth = cardData._maxHealth;
            card3D._cardData = cardData;
            cardData._card3D = card3D;
            card3D._card2D._cardBorder.Texture = cardData._cardType == CardType.Spell ? (Texture2D)ResourceLoader.Load("res://CardGame/Assets/Misc/CardBorderBlue.png") : card3D._card2D._cardBorder.Texture;
        }
    }

    public void Allign(){
        for (int i = 0; i < _cards.Count; i++){
            Card3D card3D = _cards[i];
            card3D.LerpToPosition(GlobalPosition + Vector3.Up * i * 0.005f);
            card3D.LerpToRotationDegrees(GlobalRotationDegrees);
        }
    }
    
    public override void _Process(double delta){
        Allign();
    }
}
