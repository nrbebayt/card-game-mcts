using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class Hand3D : Node3D, ControllerInterface
{ 
    [Export]
    public float _yRotation = 0;
    public List<Card3D> _cards = new();
    public Card3D _currentlyPickedCard = null;
    
    public override void _Ready(){
        foreach (var child in GetChildren()){
            if (child is Card3D card3D){
                card3D._protrudingSprite.Hide();
                card3D._card2D._cardArt.Show();
            }
        }
    }
    
    public override void _Process(double delta){
        Allign();
        MovePickedCard();
    }

    public async Task ProcessPickCardInput(){
        if (_currentlyPickedCard != null){
            _currentlyPickedCard._viewportTexture.NoDepthTest = false;
            _currentlyPickedCard.HideSecondaryGlow();
            ReleaseCardBackIntoHand();
            BoardState._currentBoardState._player._duelActor3D.ApplyPlayableGlow();
        }
        else if (BoardState._currentBoardState._player._mana < Card3D._currentlyHoveringCard._cardData._playCost){
            await Card3D._currentlyHoveringCard.ShakeAnimation(); 
        }
        else if (_cards.Contains(Card3D._currentlyHoveringCard)){
            _currentlyPickedCard = Card3D._currentlyHoveringCard;

            _currentlyPickedCard.ShowSecondaryGlow();
            _currentlyPickedCard._viewportTexture.AlphaCut = SpriteBase3D.AlphaCutMode.Disabled;
            _currentlyPickedCard._viewportTexture.NoDepthTest = true;
            _cards.Remove(_currentlyPickedCard);
            _currentlyPickedCard.SetCollisionLayerValue(1, false);
            BoardState._currentBoardState._player._duelActor3D.HidePlayableGlow();
        } 
        ApplyFullSizeZoneEffect();
    }

    private void ApplyFullSizeZoneEffect(){
        if (_currentlyPickedCard != null && _currentlyPickedCard._cardData._cardType == CardType.Spell &&
            _currentlyPickedCard._cardData._handActionType == ActionType.PlayFromHand){
            FullFieldZone.Instance._borderGlowSelectParticles.Emitting = true;
            FullFieldZone.Instance._borderGlowSelectParticles.Restart();
            FullFieldZone.Instance._borderGlowSelectParticles.Show();
        }
        else{
            FullFieldZone.Instance._borderGlowSelectParticles.Emitting = false;
            FullFieldZone.Instance._borderGlowSelectParticles.Hide();;
        }
    }

    private void Allign(){
        float spacing = 1.0f;
        float maxRotationDegrees = 6;
        float handCurveStrength = 0.25f;
        
         for (int i = 0; i < _cards.Count; i++){
            Card3D card3D = _cards[i];
            card3D._protrudingSprite.Visible = false;
            card3D._card2D._cardArt.Show();
            float horizontalOffset = (i - (_cards.Count - 1) / 2f) * spacing/Mathf.Lerp(0, Mathf.Clamp(3 - _cards.Count*0.2f, 1, 10), _cards.Count * 0.4f);
            float verticalOffset = horizontalOffset * horizontalOffset *-handCurveStrength;
            verticalOffset = _cards.Count > 8 ? verticalOffset * (3/ (float)_cards.Count) : verticalOffset;
            if (_yRotation > 0){
                verticalOffset = 0;
            }
            
            maxRotationDegrees = _cards.Count > 5 ? maxRotationDegrees * (5/ (float)_cards.Count) : maxRotationDegrees;
            
            float zOffset = i;
            float rotationDegrees = (i - (_cards.Count - 1) / 2f) * -maxRotationDegrees;
            Vector3 targetRotation = new Vector3(GlobalRotationDegrees.X, rotationDegrees, GlobalRotationDegrees.Z);
            
            card3D.LerpToRotationDegrees(targetRotation);
            if (Card3D._currentlyHoveringCard == card3D){
                card3D.LerpViewPortTextureToLocalPosition(
                    Vector3.Forward * 0.1f
                    );
            }      
            else{
                card3D.LerpViewPortTextureToLocalPosition(
                    Vector3.Zero
                );
            }
            card3D._viewportTexture.RenderPriority = 20+(int)(GlobalPosition.Z*10) + i;
            
            card3D.LerpToPosition(
                GlobalPosition 
                + Vector3.Right * horizontalOffset 
                + Vector3.Forward * verticalOffset 
                + Vector3.Up * zOffset*0.01f
                );
        }
    }

    private void MovePickedCard(){
        if (_currentlyPickedCard == null){
            return;
        }
        Vector3 projectedMousePos = Util.Instance.GetViewport().GetCamera3D().ProjectPosition(Util.Instance.GetGlobalMousePosition(), 1.8f);
        _currentlyPickedCard.GlobalPosition = projectedMousePos;
        _currentlyPickedCard.RotationDegrees = RotationDegrees;
    }

    private void ReleaseCardBackIntoHand(){
        int index = 0;
        for (int i = 0; i < _cards.Count; i++){
            if (_currentlyPickedCard.GlobalPosition.X > _cards[i].GlobalPosition.X){
                index = i + 1;
            }
        }
        _cards.Insert(index, _currentlyPickedCard);
        _currentlyPickedCard.SetCollisionLayerValue(1, true);
        _currentlyPickedCard = null;
        Card3D._currentlyHoveringCard = null;
    }
}
