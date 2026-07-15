using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

[Tool]
public partial class Card3DFieldZone : Area3D, HoverableCardInterface
{
    [Export] public GpuParticles3D _borderGlowSelectParticles;
    [Export] public Sprite3D _zoneBorder;
    [Export] public Sprite3D _hoveringRect;
    [Export] public Color _modulate = new Color(1,1,1,1);
    [Export] public int _index;
    public static List<Card3DFieldZone> _allCard3DFieldZones = new();
    public static Card3DFieldZone _currentlyHoveringZone;
    public Card3D _currentCard;
    
    public override void _EnterTree(){
        _allCard3DFieldZones.Add(this);
    }

    public void OnHoverEnter(){
        if (CardBattle.Instance._playerDuelActor3D._hand3D._currentlyPickedCard == null){
            return;
        }

        if (_currentCard != null){
            return;
        }

        if (_index >= 3){
            return;
        }

        if (CardBattle.Instance._playerDuelActor3D._hand3D._currentlyPickedCard._cardData._cardType == CardType.Spell &&
            CardBattle.Instance._playerDuelActor3D._hand3D._currentlyPickedCard._cardData._handActionType ==
            ActionType.PlayFromHand){
            return;
        }
        _hoveringRect.Show();
    }

    public void OnHoverExit(){
        _currentlyHoveringZone?.OnUnsetCurrentlyHoveringZone();
        _currentlyHoveringZone = null;
        if (CardBattle.Instance._playerDuelActor3D._hand3D._currentlyPickedCard == null){
            return;
        }
        _hoveringRect.Hide();
    }
    
    public static void SetCurrentlyHoveringZone(HoverableCardInterface hoverable){
        if (_currentlyHoveringZone == hoverable){
            return;
        }

        if (hoverable is Card3DFieldZone){
            _currentlyHoveringZone = hoverable as Card3DFieldZone;
        }
        _allCard3DFieldZones.ForEach(
            zone => {
                if (zone != _currentlyHoveringZone){
                    zone.OnUnsetCurrentlyHoveringZone();
                }
            });
        _currentlyHoveringZone?.OnSetCurrentlyHoveringZone();
    }

    private void OnSetCurrentlyHoveringZone(){
        _currentCard?.ShowBorderGlow();
    }
    
    private void OnUnsetCurrentlyHoveringZone(){
        _zoneBorder.Position = new Vector3(0, 0, 0);
        _currentCard?.HideBorderGlow();
    }
    
    public override void _Process(double delta){
        _zoneBorder.Modulate = _modulate;
    }
}
