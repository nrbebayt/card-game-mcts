using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCTS.Scripts;

public partial class CardBattle : Node3D, ControllerInterface
{
    [Export] public DuelActor3D _playerDuelActor3D;
    [Export] public DuelActor3D _opponentDuelActor3D;
    [Export] public Card3DFieldZone
        [] _playerZones;
    [Export] public Card3DFieldZone
        [] _opponentZones;
    [Export] public RichTextLabel 
        _effectDescription;
    [Export] public TextureRect 
        _infoBoxCreatureImage;
    [Export] public Camera3D _camera;
    [Export] public Button _endTurnButton;
    [Export] public bool _opponentGoFirst;
    
    public static CardBattle Instance;
    public static float _displayScale = 1.0f;
    
    private static HoverableCardInterface _currentlyHovering;
    private Task _enemyTurnTask = Task.CompletedTask;
    private Task _effectTask = Task.CompletedTask;
    private Task _chooseTargetTask = Task.CompletedTask;
    private Task _pickCardTask = Task.CompletedTask;
    private Task _activateFieldEffectTask = Task.CompletedTask;
    private Task _placeCardTask = Task.CompletedTask;
    private Task<bool> _handleLifeDiffTask = Task.FromResult(false);
    private static float _turnTime = 0;
    private static float _totalTurnTimePlayer = 0;
    private static float _totalTurnTimeOpponent = 0;
    private static int _turnCount = 1;
    private int _playerWins = 0;
    private int _opponentWins = 0;
    
    [Signal]
    public delegate void MouseMovedEventHandler();
    [Signal]
    public delegate void ForceMouseMovedEventHandler();
    
    public override void _EnterTree(){
        Instance = this;
        (this as ControllerInterface).PushStack();
        MouseMoved += HandleHoverCard;
        ForceMouseMoved += HoverCard;
    }
    
    public override void _Ready(){
        CardManager._player._duelActor3D.SyncManaVisuals(CardManager._player);
        CardManager._opponent._duelActor3D.SyncManaVisuals(CardManager._player);
        CardManager._player._duelActor3D.SyncHealthVisuals(CardManager._player);
        CardManager._opponent._duelActor3D.SyncHealthVisuals(CardManager._player);
        
        Control textLabel = DisplayTurnChangeText("Your turn!");
        
        Task.Run(async () => {
            await Task.Delay(2000);
            textLabel.QueueFree();
        });
    }
    
    public override void _Process(double delta){
        if ((this as ControllerInterface).IsActionJustPressed(ControllerInterface.LEFT_CLICK)){
            if (!_effectTask.IsCompleted || !_chooseTargetTask.IsCompleted || !_enemyTurnTask.IsCompleted){
                return;
            }
            
            //Hover on zone
            if (_currentlyHovering is Card3DFieldZone hoveringZone){
                //Place currentlyPickedCard
                int zoneIndex = _playerZones.Contains(hoveringZone) 
                    ? Array.IndexOf(_playerZones, hoveringZone) 
                    : 3 + Array.IndexOf(_opponentZones, hoveringZone);
                
                if (_playerDuelActor3D._hand3D._currentlyPickedCard != null){
                    if (_playerDuelActor3D._hand3D._currentlyPickedCard._cardData._cardType == CardType.Creature && zoneIndex < 3 && _playerZones[zoneIndex]._currentCard == null){
                        PlaceCard(_playerDuelActor3D._hand3D._currentlyPickedCard._cardData, zoneIndex);
                        foreach (var zone in _playerZones){
                            zone._borderGlowSelectParticles.Emitting = false;
                            zone._borderGlowSelectParticles.Hide();
                        }
                    }

                    if (_playerDuelActor3D._hand3D._currentlyPickedCard?._cardData._cardType == CardType.Spell && FullFieldZone.IsHovering()){
                        _playerDuelActor3D._hand3D._cards.Remove(_playerDuelActor3D._hand3D._currentlyPickedCard);
                        _activateFieldEffectTask = ActivateFieldEffect(_playerDuelActor3D._hand3D._currentlyPickedCard._cardData, BoardState._currentBoardState, new BoardState(BoardState._currentBoardState));
                        _playerDuelActor3D._hand3D._currentlyPickedCard = null;
                        FullFieldZone.Instance._borderGlowSelectParticles.Hide();
                        FullFieldZone.Instance._hoveringRect.Hide();
                        
                    }
                    
                    return;
                }
                
                //Activate effect
                if (hoveringZone._currentCard != null){
                    List<Card3D> damaged = new();
                    List<Card3D> healed = new();
                    foreach (var zone in _opponentZones){
                        if (zone._currentCard != null){
                            damaged.Add(zone._currentCard);
                        }
                    }
                    
                    foreach (var zone in _playerZones){
                        if (zone._currentCard != null){
                            healed.Add(zone._currentCard);
                        }
                    }

                    if (_activateFieldEffectTask.IsCompleted && hoveringZone._index < 3){
                        _activateFieldEffectTask = ActivateFieldEffect(hoveringZone._currentCard._cardData, BoardState._currentBoardState, new BoardState(BoardState._currentBoardState));
                    }
                }
                
            }
            
            //Picked Card. Zones highlighted
            if (_pickCardTask.IsCompleted){
                _pickCardTask = _playerDuelActor3D._hand3D.ProcessPickCardInput();
            }
            if (_playerDuelActor3D._hand3D._currentlyPickedCard != null && _playerDuelActor3D._hand3D._currentlyPickedCard._cardData._cardType != CardType.Spell){
                foreach (var zone in _playerZones){
                    if(zone._currentCard != null) continue;
                    zone._borderGlowSelectParticles.Show();
                    zone._borderGlowSelectParticles.Restart();
                    zone._borderGlowSelectParticles.Emitting = true;
                }
            } 
            else{
                foreach (var zone in _playerZones){
                    zone._borderGlowSelectParticles.Emitting = false;
                    zone._borderGlowSelectParticles.Hide();
                }
            }
        }

        HandleShootRay();
    }

    private async void PlaceCard(CardData cardData, int zoneIndex){
        BoardState._currentBoardState._turnPlayer.ExecuteCardAction(BoardState._currentBoardState, cardData._handActionType, cardData, zoneIndex);

        _placeCardTask = PlaceCard3D(cardData, zoneIndex);
        await _placeCardTask;
        BoardState._currentBoardState._turnPlayer._duelActor3D.SyncManaVisuals(BoardState._currentBoardState._turnPlayer);
        ForceCardMoveEvent();
        BoardState._currentBoardState._player._duelActor3D.ApplyPlayableGlow();
    }

    private async Task PlaceCard3D(CardData cardData, int zoneIndex){
        if (cardData._cardType == CardType.Creature){
            Card3DFieldZone zone = Card3DFieldZone._allCard3DFieldZones[zoneIndex];
            cardData._card3D._zone = zone;
            await cardData._card3D.PlaceCard(zone);
        }
        else{
            cardData._card3D.QueueFree();
        }
    }

    private async Task ActivateFieldEffect(CardData cardData, BoardState oldBoardState, BoardState newBoardState){
        if (cardData._fieldEffectUsed && BoardState._currentBoardState._isPlayerTurn){
            await cardData._card3D.ShakeAnimation("Already used this turn!");
            return;
        }
        
        if (BoardState._currentBoardState._player._mana < cardData._fieldEffectCost && BoardState._currentBoardState._isPlayerTurn){
            await cardData._card3D.ShakeAnimation();
            return;
        }
        
        Vector2 textPosition = cardData._cardType == CardType.Spell 
            ? new Vector2(1920-150, 1080) * 0.5f  * _displayScale 
            : _camera.UnprojectPosition(cardData._card3D.GlobalPosition) + new Vector2(20, -150) * _displayScale; 
        Control text = DisplayTurnChangeText(cardData._effectText 
            , textPosition);
        
        text.Scale = new Vector2(0.60f, 0.60f) * _displayScale;
        float startTime = Time.GetTicksMsec();
        
        if (cardData._fieldActionType == ActionType.ActivateFieldEffect){
            await cardData._card3D.StartEffectAnimation(cardData._cardType == CardType.Spell);
            newBoardState._turnPlayer._duelActor3D.SyncManaVisuals(newBoardState._turnPlayer);
            if (BoardState._currentBoardState._isPlayerTurn){
                newBoardState._turnPlayer.ExecuteCardAction(newBoardState, cardData._fieldActionType, cardData);
                BoardState._currentBoardState._turnPlayer._duelActor3D.ApplyPlayableGlow();
            }
        }
        else{ 
            cardData._card3D.StartEffectAnimation(cardData._cardType == CardType.Spell);
            _playerDuelActor3D.HidePlayableGlow();
            if (BoardState._currentBoardState._isPlayerTurn){
                _chooseTargetTask = ChooseTarget(newBoardState, cardData);
                await _chooseTargetTask;
            }
        }
        
        if (BoardState._currentBoardState._isPlayerTurn){
            BoardState._currentBoardState._turnPlayer._duelActor3D.ApplyPlayableGlow();
        }
        
        BoardState._currentBoardState._turnPlayer._duelActor3D.SyncManaVisuals(BoardState._currentBoardState._turnPlayer);
        _effectTask = cardData._card3D.ExecuteEffectAnimation(oldBoardState, newBoardState);
        await _effectTask;
        
        BoardState._currentBoardState = newBoardState;
        if (cardData._cardType == CardType.Creature){
            cardData._card3D.EndEffectAnimation();
        }
        else{
            await Task.Delay(1000);
            cardData._card3D.Position = new Vector3(0,10000,0);
        }
        
        _handleLifeDiffTask = HandleLifeDiff(newBoardState, oldBoardState);
        
        bool gameOver = await _handleLifeDiffTask;
        if (gameOver){
            await GameOver();
        }
        
        ForceCardMoveEvent();
        
        Task.Run(async () => {
            GD.Print("Time.GetTicksMsec()" + Time.GetTicksMsec());
            GD.Print("startTime" + startTime);
            float timeToWait = 1000 - (Time.GetTicksMsec() - startTime);
            if (timeToWait > 0){
                await Task.Delay((int)timeToWait);
                GD.Print("awaiting Done " + timeToWait);
                text.QueueFree();
            }
            else{
                text.QueueFree();
            }
        });

        _opponentDuelActor3D.SyncHealthVisuals(newBoardState._opponent);
        _playerDuelActor3D.SyncHealthVisuals(newBoardState._player);
    }

    public async Task GameOver(){
        TweenF.To(_camera, Node3D.PropertyName.Position, _camera.Position + Vector3.Up * 1.5f, 1f, Tween.TransitionType.Cubic, Tween.EaseType.Out);
        await Task.Delay(600);
        
        Node node = Util.Instantiate("res://CardGame/Scenes/GameOver.tscn") as Node2D;
        AddChild(node);
        
        int opponentLife = BoardState._currentBoardState._opponent._life;
        int playerLife = BoardState._currentBoardState._player._life;
        string winnerText = "";
        
        if (opponentLife <= 0 && playerLife > 0){
            winnerText = "You won!";
        }
        else if (opponentLife > 0 && playerLife <= 0){
            winnerText = "You lost!";
        }
        else if (opponentLife <= 0 && playerLife <= 0){
            winnerText = "It's a draw!";
        }

        node.GetChild(0).GetChild(0).GetChild(0).GetChild<RichTextLabel>(0).Text = winnerText;
        await Task.Delay(500000);
    }

    public async Task EndTurn(){
        _totalTurnTimePlayer += Time.GetTicksMsec()/1000f - _turnTime;
        GD.Print("Turn : " + _turnCount + "| Turn Time: " + (Time.GetTicksMsec()/1000f - _turnTime) + "| Total Turn Time: " + _totalTurnTimePlayer);
        _turnTime = (int)Time.GetTicksMsec()/1000f;
        _turnCount++;
        
        Control textLabel = DisplayTurnChangeText("Opponent's turn!");
        
        BoardState oldBoardState = BoardState._currentBoardState;
        oldBoardState._turnPlayer.ResetMana();
        oldBoardState.ResetCreatures();
        BoardState newBoardState = new BoardState(BoardState._currentBoardState, true);
        newBoardState._turnPlayer._duelActor3D.SyncManaVisuals(BoardState._currentBoardState._turnPlayer);
        
        await Task.Delay(300);     
        newBoardState = await ExecuteTurnRandomly(newBoardState, oldBoardState);
        textLabel.QueueFree();
        newBoardState.ResetCreatures();
        
        for (int i = 0; i < 3; i++){
            if (_playerZones[i]._currentCard == null){
                continue;
            }
            _playerZones[i]._currentCard._cardData._fieldEffectUsed = false;
        }
        for (int i = 0; i < 3; i++){
            if (_opponentZones[i]._currentCard == null){
                continue;
            }
            _opponentZones[i]._currentCard._cardData._fieldEffectUsed = false;
        }
        
        newBoardState._turnPlayer.ResetMana();
        newBoardState = new BoardState(newBoardState, true);
        
        await Task.Delay(500);
        
        BoardState._currentBoardState._turnPlayer._duelActor3D.SyncManaVisuals(BoardState._currentBoardState._turnPlayer);
        textLabel = DisplayTurnChangeText("Your turn!");
        newBoardState._turnPlayer.Draw(false);
        BoardState._currentBoardState._player._duelActor3D.ApplyPlayableGlow();
        
        Task.Run(async () => {
            await Task.Delay(2000);
            textLabel.QueueFree();
        });
        
        _totalTurnTimeOpponent += Time.GetTicksMsec()/1000f - _turnTime;
        GD.Print("(Opponent) Turn : " + _turnCount + "| Turn Time: " + (Time.GetTicksMsec()/1000f - _turnTime) + "| Total Turn Time: " + _totalTurnTimeOpponent);
        _turnTime = (int)Time.GetTicksMsec()/1000f;
        _turnCount++;
    }

    public Control DisplayTurnChangeText(string text, Vector2? position = null){
        Vector2 startPosition = position ?? new Vector2(1300, 400) * _displayScale ;
        Control textLabel = Util.Instantiate<Control>("res://CardGame/Assets/Misc/CardLabel.tscn");
        AddChild(textLabel);
        textLabel.Scale = new Vector2(0.8f, 0.8f) * _displayScale;
        (textLabel.GetChild(0).GetChild(0) as RichTextLabel).Text = text;
        textLabel.Position = startPosition;
        TweenF.To(textLabel, Node2D.PropertyName.Position, startPosition + Vector2.Right*150 * _displayScale, 0.5f, Tween.TransitionType.Cubic, Tween.EaseType.Out);

        return textLabel;
    }

    public async Task<BoardState> ExecuteTurnRandomly(BoardState newBoardState, BoardState oldBoardState){
        newBoardState._turnPlayer.Draw(false);        
        await Task.Delay(500);

        List<ActionContext> possibleActions;
        while ((possibleActions = BoardState._currentBoardState._turnPlayer.CreateListOfPossibleActions(BoardState._currentBoardState)).Count > 0){
            ActionContext actionContext = await BoardState._currentBoardState._turnPlayer.ExecuteBestPossibleAction(BoardState._currentBoardState, possibleActions);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await HandleActionContext(actionContext, oldBoardState, newBoardState);
            
            bool gameOver = await HandleLifeDiff(newBoardState, oldBoardState);
            if (gameOver){
                await GameOver();
            }
            await Task.Delay(1000);
            BoardState._currentBoardState._turnPlayer._duelActor3D.SyncManaVisuals(BoardState._currentBoardState._turnPlayer);
            oldBoardState = BoardState._currentBoardState; 
            newBoardState = new BoardState(newBoardState, false);
        }

        return newBoardState;
    }

    public async Task RunRandomSimulations(BoardState oldBoardState){
        int gamesToPlay = 1;
        double time = Time.GetTicksMsec();
        
        for (int i = 0; i < gamesToPlay; i++){
            DuelActor player = new();
            player.SetupDeck();
            player.Draw(4);
            DuelActor opponent = new();
            opponent.SetupDeck();
            opponent.Draw(4);
            BoardState boardState = new(player, opponent, false);
            int turnCount = 0;
            
            while (!boardState.IsGameFinished()){
                if (turnCount > 100){
                    break;
                }
                if (Time.GetTicksMsec() - time >= 15){
                    await Task.Delay(1);
                    time = Time.GetTicksMsec();
                }
                turnCount++;
                boardState._turnPlayer.Draw(true);
                if (turnCount % 2 == 0){
                    await ExecuteSimulatedTurnWithMCTS(boardState);
                }
                else{
                    ExecuteSimulatedTurnRandomly(boardState);
                }
                boardState._turnPlayer.ResetMana();
                boardState.ResetCreatures();
                boardState.ChangeTurnPlayer();
            }
        }

        GD.Print("Player Wins: " + _playerWins);
        GD.Print("Opponent Wins: " + _opponentWins);
        BoardState._currentBoardState = oldBoardState;
    }

    private void ExecuteSimulatedTurnRandomly(BoardState newBoardState){
        List<ActionContext> possibleActions;
        while ((possibleActions = newBoardState._turnPlayer.CreateListOfPossibleActions(newBoardState)).Count > 0){
            newBoardState._turnPlayer.ExecuteRandomPossibleAction(newBoardState, possibleActions);
            if (newBoardState._player._life <= 0){
                _playerWins++;
                return;
            }
            if (newBoardState._opponent._life <= 0){
                _opponentWins++;
                return;
            }
        }
    }
    
    private async Task ExecuteSimulatedTurnWithMCTS(BoardState newBoardState){
        ActionContext actionContext = await MCTSController.FindBest(newBoardState, 2000);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        actionContext = BoardState._currentBoardState.CreateMatchingActionContext(actionContext);
        BoardState._currentBoardState = newBoardState;
        newBoardState._isSimulating = true;
        newBoardState._turnPlayer.ExecuteCardAction(newBoardState, actionContext._actionType, newBoardState.GetMatchingCardData(actionContext._cardDataReference), actionContext._target);
        
        if (newBoardState._player._life <= 0){
            _playerWins++;
            return;
        }
        if (newBoardState._opponent._life <= 0){
            _opponentWins++;
        }
    }

    private async Task HandleActionContext(ActionContext actionContext, BoardState oldBoardState, BoardState newBoardState){
        if (actionContext._cardDataReference._cardType == CardType.Creature && actionContext._actionType == ActionType.PlayFromHand){
            int target = actionContext._target;
            PlaceCard3D(actionContext._cardDataReference, target);
        }
        else if (actionContext._cardDataReference._cardType == CardType.Creature && (actionContext._actionType == ActionType.ActivateFieldEffect || actionContext._actionType == ActionType.ActivateFieldEffectTarget)){
            await ActivateFieldEffect(actionContext._cardDataReference, oldBoardState, newBoardState);
        }
        else if (actionContext._cardDataReference._cardType == CardType.Spell){
            _opponentDuelActor3D._hand3D._cards.Remove(actionContext._cardDataReference._card3D);
            await ActivateFieldEffect(actionContext._cardDataReference, oldBoardState, newBoardState);
        }
    }

    private async Task<bool> HandleLifeDiff(BoardState boardState, BoardState oldBoardState){
        int playerLifeDiff = oldBoardState._player._life - boardState._player._life;
        if (playerLifeDiff > 0){
            await Task.Delay(500);
            Util.SpawnText(Vector3.Zero + Vector3.Forward*0.3f, Math.Clamp(3 - boardState._player._life, 0, 3) + "/" + 3 + "creatures eliminated", Colors.Yellow, 1500);
             await Task.Delay(500);
        }
        
        int opponentLifeDiff = oldBoardState._opponent._life - boardState._opponent._life;
        if (opponentLifeDiff > 0){
            await Task.Delay(500);
            Util.SpawnText(Vector3.Zero + Vector3.Forward*0.8f, Math.Clamp(3 - boardState._opponent._life, 0, 3) + "/" + 3 + "creatures eliminated", Colors.Yellow, 1500);
             await Task.Delay(500);
        }
        
        if (boardState._player._life <= 0){
            GD.Print("PLAYER LOST");
            return true;
        }

        if (boardState._opponent._life <= 0){
            GD.Print("OPPONENT LOST");
            return true;
        }

        return false;
    }

    private async Task ChooseTarget(BoardState boardState, CardData cardData){
        ControllerInterface controllerBlocker = new ControllerBlocker();
        controllerBlocker.PushStack();

        Control textLabel = Util.Instantiate<Control>("res://CardGame/Assets/Misc/CardLabel.tscn");
        AddChild(textLabel);
        (textLabel.GetChild(0).GetChild(0) as RichTextLabel).Text = "Choose a target!\n \n \n \n";
        textLabel.AnchorsPreset = (int)Control.LayoutPreset.Center;
        
        while (true){
            await Task.Delay(10);
            if (controllerBlocker.IsActionJustPressed(ControllerInterface.LEFT_CLICK)){
                if (_currentlyHovering is Card3DFieldZone hoveringZone && hoveringZone._currentCard != null){
                    int zoneIndex = _playerZones.Contains(hoveringZone) 
                        ? Array.IndexOf(_playerZones, hoveringZone) 
                        : 3 + Array.IndexOf(_opponentZones, hoveringZone);
                    boardState._turnPlayer.ExecuteCardAction(boardState, cardData._fieldActionType, cardData, zoneIndex);
                    boardState._turnPlayer._duelActor3D.SyncManaVisuals(boardState._turnPlayer);
                    break;
                }
            }

            if (controllerBlocker.IsActionJustPressed(ControllerInterface.RIGHT_CLICK)){
                break;
            }
        }

        controllerBlocker.RemoveFromStack();
        textLabel.QueueFree();
    }

    public override void _Input(InputEvent @event){
        if (@event is InputEventMouseMotion){
            EmitSignal(SignalName.MouseMoved);
        }
        base._Input(@event);
    }

    public static void ManualCardMoveEvent(){
        
        Instance.EmitSignal(SignalName.MouseMoved);
    }
    
    public static void ForceCardMoveEvent(){
        Instance.ShootRay();
        Instance.EmitSignal(SignalName.ForceMouseMoved);
    }

    private void HandleHoverCard(){
        if (_playerDuelActor3D._hand3D._currentlyPickedCard == null && _effectTask.IsCompleted && _pickCardTask.IsCompleted && _handleLifeDiffTask.IsCompleted && _placeCardTask.IsCompleted){
            HoverCard();
        }
        else if (_playerDuelActor3D._hand3D._currentlyPickedCard?._cardData._cardType == CardType.Spell && FullFieldZone.IsHovering()){
            FullFieldZone.Instance._hoveringRect.Show();
        }
        else FullFieldZone.Instance._hoveringRect.Hide();
    }

    // Connected with CardBattle/MarginContainer/Button::button_down
    public void OnEndTurnButtonDown(){
        if (_enemyTurnTask.IsCompleted){
            _enemyTurnTask = EndTurn();
        }
    }

    private void HoverCard(){
        Card3D.SetCurrentlyHoveringCard(_currentlyHovering);
        
        Card3DFieldZone.SetCurrentlyHoveringZone(_currentlyHovering);
        foreach (var zone in _playerZones){
            zone._hoveringRect.Hide();
        }
        foreach (var zone in _opponentZones){
            zone._hoveringRect.Hide();
        }
        FullFieldZone.Instance._hoveringRect.Hide();
    }
    
    public void HandleShootRay(){
        if (!_effectTask.IsCompleted || !_pickCardTask.IsCompleted){
            return;
        }

        ShootRay();
    }

    public void ShootRay(){
        Vector2 mousePosition = (this as ControllerInterface).GetMousePosition();
        if (mousePosition == Vector2.Inf){
            return;
        }
        int rayLength = 100000;

        Vector3 from = Instance.GetViewport().GetCamera3D().ProjectRayOrigin(mousePosition);
        Vector3 to = from + Instance.GetViewport().GetCamera3D().ProjectRayNormal(mousePosition) * rayLength;
        var space = Instance.GetViewport().GetWorld3D().GetDirectSpaceState();
        var rayQuery = new PhysicsRayQueryParameters3D();
        rayQuery.From = from;
        rayQuery.To = to;
        rayQuery.CollideWithAreas = true;
        var results = space.IntersectRay(rayQuery);
        if (results.TryGetValue("collider", out var collider)){
            Node3D node3D = (Node3D)collider;
            if (node3D is HoverableCardInterface hoverable && node3D.IsVisible()){
                hoverable.OnHoverEnter();
                if (_currentlyHovering != hoverable){
                    _currentlyHovering?.OnHoverExit();
                    CardData cardData = null;
                    if (_playerDuelActor3D._hand3D._currentlyPickedCard == null){
                        if (hoverable is Card3D card3D){
                            cardData = card3D._cardData;
                        } else if (hoverable is Card3DFieldZone card3DFieldZone){
                            cardData = card3DFieldZone._currentCard?._cardData;
                        }
                    }
                    else{
                        cardData = _playerDuelActor3D._hand3D._currentlyPickedCard._cardData;
                    }

                    if (cardData != null){
                        DisplayCardInfo(cardData);
                    }
                }
                _currentlyHovering = hoverable;
            }
        }
        else{
            _currentlyHovering?.OnHoverExit();
            _currentlyHovering = null;
        }
    }

    public void DisplayCardInfo(CardData cardData){
        bool isInHand = _playerDuelActor3D._hand3D._cards.Contains(cardData._card3D);
        bool highlightPlayText =
            isInHand && cardData._playCost <= BoardState._currentBoardState._player._mana;
        string playColor = highlightPlayText ? "" : "[color=#a3a3a3]";
        string playManaColor = highlightPlayText ? "[color=#00fbff]" : "[color=#089597]";
        string playColorEnd = highlightPlayText ? "" : "[/color]";
        
        bool highlightEffectText =
            !isInHand && cardData._fieldEffectCost <= BoardState._currentBoardState._player._mana;
        string effectColor = highlightEffectText ? "" : "[color=#a3a3a3]";
        string effectManaColor = highlightEffectText ? "[color=#00fbff]" : "[color=#089597]";
        string effectColorEnd = highlightEffectText ? "" : "[/color]";
        
        string healthColor = highlightEffectText ? "[color=#40f960]" : "[color=#248635]";
        
        string health = cardData._cardType == CardType.Creature
            ? "\n \n \n \n                     " + healthColor + "HP: [" + cardData._card3D._currentDisplayHealth + "/" + cardData._maxHealth + "][/color]"
            : "\n \n \n \n";

        string effectPreText = cardData._cardType == CardType.Creature 
            ? "On the field: \n" + "(Pay " + effectManaColor + cardData._fieldEffectCost + " Mana[/color] for effect)" 
            : "" ;
        
        _effectDescription.Text =
            playColor + 
            cardData._cardName + " (Pay " + playManaColor + cardData._playCost 
            + " Mana[/color])"
            + health
            + "\n \n"
            + playColorEnd
            + effectColor
            + effectPreText
            + "\n" + cardData._effectText
            + effectColorEnd;
        
        _infoBoxCreatureImage.Texture = cardData._card3D._card2D._cardArt.Texture;
    }
}