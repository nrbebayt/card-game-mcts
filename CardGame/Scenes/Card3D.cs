using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mime;
using System.Threading.Tasks;

[Tool]
public partial class Card3D : Area3D, HoverableCardInterface
{
    [Export] public Card2D _card2D;
    [Export] public SubViewport _subViewport;
    [Export] public ProtrudingSprite3D _protrudingSprite;
    [Export] public Sprite3D _viewportTexture;
    [Export] public GpuParticles3D _borderGlowParticles;
    [Export] public GpuParticles3D _secondaryGlowParticles;
    [Export] private bool _isCollisionTrigger = true;
    [Export] private Control _healthLabel;
    public CardData _cardData;
    public List<Card3D> _owningList;
    public static Card3D _currentlyHoveringCard;
    public float _currentDisplayHealth;
    public Card3DFieldZone _zone;
    
    private static List<Card3D> _allCards = new();
    private Vector3 _currentPosition;

    public override void _EnterTree(){
        _subViewport.Size = (Vector2I)_card2D._cardBorder.Texture.GetSize();
    }

    public override void _Ready(){
        if (Engine.IsEditorHint()) return;
        _allCards.Add(this);
    }
    
    public void MoveCardToOtherList(List<Card3D> to){
        _owningList?.Remove(this);
        to.Add(this);
        _owningList = to;
    }
    
    public void LerpToPosition(Vector3 destination){
        GlobalPosition = LerpUtil.Lerp(GlobalPosition, destination, GetProcessDeltaTime() * 8f);
    }
    
    public void LerpToScale(Vector3 destination){
        Scale = LerpUtil.Lerp(Scale, destination, GetProcessDeltaTime() * 8f);
    }
    
    public void LerpViewPortTextureToLocalPosition(Vector3 destination){
        _viewportTexture.Position = LerpUtil.Lerp(_viewportTexture.Position, destination, GetProcessDeltaTime() * 16f);
    }

    public void ResetViewPortTexturePosition(){
        _viewportTexture.Position = Vector3.Zero;
    }
    
    public void ResetViewPortTexturePositionTween(){
        TweenF.To(_viewportTexture, PropertyName.Position, Vector3.Zero, 0.2f, Tween.TransitionType.Linear, Tween.EaseType.InOut);
    }
    
    public void LerpToRotationDegrees(Vector3 destination){
        GlobalRotationDegrees = LerpUtil.Lerp(GlobalRotationDegrees, destination, GetProcessDeltaTime() * 5f);
    }

    public void OnHoverEnter(){
    }
    
    public void OnHoverExit(){
        _currentlyHoveringCard?.HideBorderGlow();
        _currentlyHoveringCard = null;
    }

    public static void SetCurrentlyHoveringCard(HoverableCardInterface card){
        if (_currentlyHoveringCard == card){
            return;
        }

        if (card is Card3D){
            _currentlyHoveringCard = card as Card3D;
        }
        _allCards.ForEach(card3D => {
            if (card3D != _currentlyHoveringCard && card3D.GetCollisionLayerValue(1)){
                card3D.HideBorderGlow();
            }
        });
        _currentlyHoveringCard?.ShowBorderGlow();
    }
    
    public async Task PlaceCard(Card3DFieldZone zone){
        SetCollisionLayerValue(1, false);
        _owningList.Remove(this);
        ResetViewPortTexturePositionTween();
        _viewportTexture.NoDepthTest = false;
        
        zone._hoveringRect.Hide(); 
        CardBattle.Instance._playerDuelActor3D._hand3D._currentlyPickedCard = null;
        HideSecondaryGlow();
        
        await PlaceAnimation(zone);
        
        Vector2 labelPosition = CardBattle.Instance.GetViewport().GetCamera3D().UnprojectPosition(GlobalPosition);
        (_healthLabel.GetChild(0).GetChild(0) as  RichTextLabel).Text = "HP: " + _cardData._health + "/" +_cardData._maxHealth;
        _currentDisplayHealth = _cardData._health;
        _healthLabel.GlobalPosition = labelPosition;    
        CardBattle.ManualCardMoveEvent();
    }

    public async Task ShakeAnimation(string reason = "Not enough MANA!"){
        async Task ShakeTask(){
            await TweenF.ToAndBack(_viewportTexture, Node3D.PropertyName.RotationDegrees, _viewportTexture.RotationDegrees+new Vector3(0, 20,0), 0.25f, Tween.TransitionType.Cubic, Tween.EaseType.InOut);
            await TweenF.ToAndBack(_viewportTexture, Node3D.PropertyName.RotationDegrees, _viewportTexture.RotationDegrees+new Vector3(0,20,0), 0.45f, Tween.TransitionType.Cubic, Tween.EaseType.InOut);
        } 
        
        await Task.WhenAll(
            Util.SpawnText(GlobalPosition, reason, Color.FromString("00fbff", Colors.LightBlue), 500),
            ShakeTask()
            );
        CardBattle.ForceCardMoveEvent();
    }

    private async Task PlaceAnimation(Card3DFieldZone zone){
        Task task = TweenF.To(this, Node3D.PropertyName.GlobalPosition, zone.GlobalPosition, 0.5f, Tween.TransitionType.Back, Tween.EaseType.InOut);
        TweenF.To(this, Node3D.PropertyName.RotationDegrees, zone.RotationDegrees, 0.5f, Tween.TransitionType.Back, Tween.EaseType.InOut);
        await task;
        
        _currentPosition = Position;
        zone._currentCard = this;
        _protrudingSprite.Show();
        await TweenF.From(_protrudingSprite, Node3D.PropertyName.Scale, new Vector3(0.1f,0.1f, 0.1f), 0.5f, Tween.TransitionType.Circ, Tween.EaseType.Out);
    }

    public async Task StartEffectAnimation(bool isSpell){
        StartBorderGlow(Colors.White, 1);
        if (isSpell){
            await TweenF.To(this, PropertyName.GlobalPosition, new Vector3(0,0.5f,-0.2f), 0.3f, Tween.TransitionType.Back, Tween.EaseType.InOut);
        }
        else{
            await TweenF.To(this, PropertyName.Position, _currentPosition + Vector3.Forward*0.1f, 0.3f, Tween.TransitionType.Back, Tween.EaseType.InOut);
        }
    }
    
    public async Task EndEffectAnimation(){
        EndBorderGlow();
        await TweenF.To(this, PropertyName.Position, _currentPosition, 0.3f, Tween.TransitionType.Back, Tween.EaseType.InOut);
        CardBattle.ManualCardMoveEvent();
    }

    public struct CardDiffValueStruct : IEquatable<CardDiffValueStruct>
    {
        public CardData _cardData;
        public int _diffAmount;

        public bool Equals(CardDiffValueStruct other){
            return Equals(_cardData, other._cardData) && _diffAmount == other._diffAmount;
        }

        public override bool Equals(object obj){
            return obj is CardDiffValueStruct other && _cardData.Equals(other._cardData);
        }

        public override int GetHashCode(){
            return HashCode.Combine(_cardData, _diffAmount);
        }
    }
    
    public async Task ExecuteEffectAnimation(BoardState oldBoardState, BoardState newBoardState){
        List<List<CardDiffValueStruct>> affected = CollectAffectedCardLists(oldBoardState._boardCards, newBoardState._boardCards);
        
        await ExecuteEffectAnimation(
            affected[0], 
            affected[1],
            affected[2]
            );
    }

    public List<List<CardDiffValueStruct>> CollectAffectedCardLists(CardData[] oldFieldCards, CardData[] newFieldCards){
        List<CardDiffValueStruct> damaged = new();
        for (int i = 0; i < 6; i++){
            CardData oldCard = oldFieldCards[i];
            CardData newCard = newFieldCards[i];
            int? healthDiff = newCard?._turnDamage;
            if (healthDiff > 0){
                CardDiffValueStruct cardDiffValueStruct = new(){
                    _cardData = newCard,
                    _diffAmount = -(int)healthDiff
                };
                damaged.Add(cardDiffValueStruct);
            }
        }
        
        List<CardDiffValueStruct> healed = new();
        for (int i = 0; i < 6; i++){
            CardData oldCard = oldFieldCards[i];
            CardData newCard = newFieldCards[i];
            int? healthDiff = newCard?._turnHeal;
            if (healthDiff > 0){
                CardDiffValueStruct cardDiffValueStruct = new(){
                    _cardData = newCard,
                    _diffAmount = (int)healthDiff
                };
                healed.Add(cardDiffValueStruct);
            }
        }
        
        List<CardDiffValueStruct> affected = new();
        for (int i = 0; i < 6; i++){
            CardData oldCard = oldFieldCards[i];
            CardData newCard = newFieldCards[i];
            if (CardData.CheckDiff(oldCard, newCard)){
                CardDiffValueStruct cardDiffValueStruct = new(){
                    _cardData = newCard,
                };
                affected.Add(cardDiffValueStruct);
            }
        }
        
        return[damaged, healed, affected];
    }
    
    private async Task ExecuteEffectAnimation(List<CardDiffValueStruct> damagedCards, List<CardDiffValueStruct> healedCards = null, List<CardDiffValueStruct> affectedCards = null){
        if (damagedCards.Count == 0 && healedCards.Count == 0 && affectedCards.Count == 0){
            await Task.Delay(300);
        }

        await ExecuteTargetLineAnimation(damagedCards, Colors.Red);
        await ExecuteTargetLineAnimation(healedCards, Colors.Green);
    }

    private async Task ExecuteTargetLineAnimation(List<CardDiffValueStruct> affectedCards, Color lineColor){
        if (affectedCards.Count == 0){
            return;
        }
        
        List<TargetLine> targetLines = new();
        
        foreach (var card in affectedCards){
            if (card._cardData._card3D._currentDisplayHealth == 0){
                continue;
            }
            
            TargetLine targetLine = Util.Instantiate<TargetLine>("res://CardGame/Scenes/TargetLine.tscn");
            CardBattle.Instance.AddChild(targetLine);
            targetLine.Curve.ClearPoints();
            targetLine.GlobalPosition = Vector3.Zero;

            Vector3 start = GlobalPosition;
            Vector3 end = card._cardData._card3D.GlobalPosition + Vector3.Up * 0.01f;
            targetLine.Curve.AddPoint(start, null, new Vector3(0,0.35f,0));
            targetLine.Curve.AddPoint(end, new Vector3(0,0.35f,0));
            targetLines.Add(targetLine);
            targetLine._gpuParticles.Hide();
            targetLine._csgPolygon.Show();
            ShaderMaterial material = targetLine._csgPolygon.MaterialOverride as ShaderMaterial;
            material.SetShaderParameter("color", lineColor);
            material.SetShaderParameter("start_time", -Util._accumulatedTime);
        }

        if (targetLines.Count == 0){
            return;
        }
        
        await Task.Delay(500);
        
        AnimationPlayer moveTargetLineAnimation = new();
        foreach (var targetLine in targetLines){
            targetLine._gpuParticles.Show();
            (targetLine._gpuParticles.MaterialOverride as StandardMaterial3D).AlbedoColor = lineColor;
            targetLine._animationPlayer.Advance(0.1f);
            targetLine._animationPlayer.Play("Move");
            moveTargetLineAnimation = targetLine._animationPlayer;
            (targetLine._explodeEffect.ProcessMaterial as ParticleProcessMaterial).Color = lineColor;
            targetLine._explodeEffect.OneShot = true;
        }

        await ToSignal(moveTargetLineAnimation, AnimationPlayer.SignalName.AnimationFinished);
        
        targetLines.ForEach(targetLine => {
            targetLine._csgPolygon.Hide();
        });
        
        foreach (var card in affectedCards){
            if (card._cardData._card3D._currentDisplayHealth == 0){
                continue;
            }
            GD.Print("health" + card._cardData._card3D._cardData._health);
            float displayHealth = card._cardData._card3D._currentDisplayHealth + card._diffAmount;
            float clampedDisplayHealth = Math.Clamp(displayHealth, 0, card._cardData._maxHealth);
            int spawnedNumber = card._diffAmount;
            if (displayHealth > clampedDisplayHealth){
                spawnedNumber = int.MaxValue;
            }
            string numberText = spawnedNumber > 0 ? "+" + spawnedNumber.ToString() : spawnedNumber.ToString();
            if (spawnedNumber == int.MaxValue){
                numberText = "MAX";
            }
            Util.SpawnText(card._cardData._card3D.GlobalPosition, numberText, new Color(lineColor.R+0.5f, lineColor.G+0.5f, lineColor.B+0.5f));
            
            card._cardData._card3D._currentDisplayHealth = clampedDisplayHealth;
            (card._cardData._card3D._healthLabel.GetChild(0).GetChild((0)) as  RichTextLabel).Text = 
                "HP: " + clampedDisplayHealth + "/" + card._cardData._card3D
                    ._cardData._maxHealth;

            card._cardData._card3D.HideBorderGlow();
            card._cardData._card3D.OneShotBorderGlow(lineColor, 3);

            async Task AffectedTween(){
                TweenF.ToAndBack(card._cardData._card3D, Node2D.PropertyName.RotationDegrees, card._cardData._card3D.RotationDegrees + new Vector3(0,-15,0), 0.5f, Tween.TransitionType.Elastic, Tween.EaseType.Out,  Tween.EaseType.InOut, Tween.TransitionType.Back);
                await TweenF.ToAndBack(card._cardData._card3D, Node2D.PropertyName.Position, card._cardData._card3D.Position + Vector3.Up*0.1f, 0.2f, Tween.TransitionType.Elastic, Tween.EaseType.Out,  Tween.EaseType.InOut, Tween.TransitionType.Back);
            }

            async Task KilledTween(){
                await AffectedTween();
                await Task.Delay(200);
                await TweenF.To(card._cardData._card3D._protrudingSprite._creatureSprite3D, Node3D.PropertyName.Scale, new Vector3(0.1f,0.1f, 0.1f), 0.5f, Tween.TransitionType.Circ, Tween.EaseType.In);
                card._cardData._card3D._protrudingSprite._creatureSprite3D.Hide();
                await Task.Delay(100);
                Vector3 textPosition = card._cardData._card3D.GlobalPosition + new Vector3(0,0, card._cardData._card3D.GlobalPosition.X * 0.4f);
                await TweenF.To(card._cardData._card3D, Node2D.PropertyName.Position, card._cardData._card3D.Position + new Vector3(0,0,1), 0.8f, Tween.TransitionType.Back, Tween.EaseType.In);
                
                card._cardData._card3D.Hide();
                card._cardData._card3D._healthLabel.Scale = Vector2.Zero;
                Util.SpawnText(textPosition, "Eliminated!", Colors.White, 1000, 0.8f);
            }
            
            if (clampedDisplayHealth == 0){
                card._cardData._card3D._zone._currentCard = null;
                Card3DFieldZone._currentlyHoveringZone = null;
                card._cardData._card3D._zone = null;
                KilledTween();
            }
            else{
                AffectedTween();
            }
        }

        await ToSignal(targetLines.Last()._explodeEffect, GpuParticles3D.SignalName.Finished);
        
        foreach (var targetLine in targetLines){
            targetLine.QueueFree(); 
        }
    }

    public void HideBorderGlow(){
        _borderGlowParticles.Emitting = false;
        _borderGlowParticles.Hide();
    }

    public void ShowBorderGlow(){
        _borderGlowParticles.Emitting = true;
        _borderGlowParticles.Show();
        _borderGlowParticles.Restart();
    }
    
    public void HideSecondaryGlow(){
        _secondaryGlowParticles.Emitting = false;
        _secondaryGlowParticles.SpeedScale = 1.0;
        _secondaryGlowParticles.OneShot = false;
        _secondaryGlowParticles.Hide();
    }

    public void ShowSecondaryGlow(){
        _secondaryGlowParticles.Emitting = true;
        _secondaryGlowParticles.Show();
        _secondaryGlowParticles.Restart();
    }

    public async void OneShotBorderGlow(Color color = default, float speed = 1){
        Color oldColor = (_secondaryGlowParticles.ProcessMaterial as ParticleProcessMaterial).Color;
        (_secondaryGlowParticles.ProcessMaterial as ParticleProcessMaterial).Color = color == default ? oldColor : color;
        _secondaryGlowParticles.SpeedScale = speed;
        _secondaryGlowParticles.OneShot = true;
        ShowSecondaryGlow();
        while (_secondaryGlowParticles.IsEmitting()){
            await Task.Delay(100);
        }
        _secondaryGlowParticles.SpeedScale = 1;
        (_secondaryGlowParticles.ProcessMaterial as ParticleProcessMaterial).Color = oldColor;
        HideSecondaryGlow();
    }
    
    public void StartBorderGlow(Color color = default, float speed = 1){
        Color oldColor = (_secondaryGlowParticles.ProcessMaterial as ParticleProcessMaterial).Color;
        (_secondaryGlowParticles.ProcessMaterial as ParticleProcessMaterial).Color = color == default ? oldColor : color;
        _secondaryGlowParticles.SpeedScale = speed;
        ShowSecondaryGlow();
    }
    public void EndBorderGlow(Color color = default){
        _secondaryGlowParticles.SpeedScale = 1;
        HideSecondaryGlow();
    }
}
