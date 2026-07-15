using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic;

public partial class Util : Node2D
{
    public static Util Instance = new();
    public static float _accumulatedTime;

    private Util(){
        Instance = (this);
    }
    
    public override void _EnterTree(){
        Instance = this;
    }
    
    public override void _Process(double delta){
        AccumulateShaderTime(delta);
    }
    
    private void AccumulateShaderTime(double delta){
        _accumulatedTime += (float)delta;
        RenderingServer.GlobalShaderParameterSet("time", _accumulatedTime);
    }

    public static Node Instantiate(string sceneName, ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse){
        
        Resource sceneResource = ResourceLoader.Load(sceneName, "", cacheMode);
        PackedScene scene = (PackedScene)sceneResource;
        Node node = scene.Instantiate();
        
        return node;
    }
    
    public static T Instantiate<T>(string sceneName) where T : Node{
        PackedScene scene = GD.Load<PackedScene>(sceneName);
        T node = scene.Instantiate<T>();

        return node;
    }
    
    public static async Task SpawnText(Vector3 position, string number, Color color, int millisecondsDelayAfter = 1000, float scaleMultiplier = 1){
        Control label = Instantiate<Control>("res://CardGame/Assets/Misc/CardLabel.tscn");
        Instance.AddChild(label);
        label.ZIndex = 999;
        Vector2 labelPosition = Instance.GetViewport().GetCamera3D().UnprojectPosition(position) + new Vector2(0, -50) * CardBattle._displayScale;
        label.GlobalPosition = labelPosition;
        label.Modulate = color;
        label.Scale *= scaleMultiplier;

        (label.GetChild(0).GetChild(0) as RichTextLabel).Text = number;
        await TweenF.ToAndBack(label, Node2D.PropertyName.Position, label.Position + Vector2.Up * 20 * CardBattle._displayScale, 0.3f,
            Tween.TransitionType.Linear, Tween.EaseType.Out, Tween.EaseType.In, Tween.TransitionType.Back);
        await Task.Delay(millisecondsDelayAfter);
        label.QueueFree();
    }
}
