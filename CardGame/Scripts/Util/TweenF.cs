using Godot;
using System;
using System.Threading.Tasks;

public partial class TweenF : Node
{
    public static async Task To<T>(T node, string property, Variant finalVal, float duration, Tween.TransitionType transitionType = Tween.TransitionType.Linear, Tween.EaseType easeType = Tween.EaseType.In) where T: GodotObject{
        Tween tween = Util.Instance.CreateTween();
        tween
            .TweenProperty(node, property, finalVal, duration)
            .SetTrans(transitionType)
            .SetEase(easeType);
        
        await tween.ToSignal(tween, Tween.SignalName.Finished);
    }
    
    public static async Task From<T>(T node, string property, Variant startVal, float duration, Tween.TransitionType transitionType = Tween.TransitionType.Linear, Tween.EaseType easeType = Tween.EaseType.In) where T: GodotObject{
        Variant originalVal = node.Get(property);
        node.Set(property, startVal);
        
        Tween tween = Util.Instance.CreateTween();
        tween
            .TweenProperty(node, property, originalVal, duration)
            .SetTrans(transitionType)
            .SetEase(easeType);

        await tween.ToSignal(tween, Tween.SignalName.Finished);
    }
    
    public static async Task ToAndBack<T>(T node, string property, Variant finalVal, float duration, Tween.TransitionType transitionOne = Tween.TransitionType.Linear, Tween.EaseType easeOne = Tween.EaseType.Out, Tween.EaseType easeTwo = Tween.EaseType.In, Tween.TransitionType transitionTwo = Tween.TransitionType.Linear) where T: GodotObject{
        Variant originalVal = node.Get(property);
        
        Tween tween = Util.Instance.GetTree().CreateTween();
        tween
            .TweenProperty(node, property, finalVal, duration/2f)
            .SetTrans(transitionOne)
            .SetEase(easeOne);
        
        await tween.ToSignal(tween, Tween.SignalName.Finished);
        
        tween = Util.Instance.GetTree().CreateTween();
        tween
            .TweenProperty(node, property, originalVal, duration/2f)
            .SetTrans(transitionTwo)
            .SetEase(easeTwo);
        
        await tween.ToSignal(tween, Tween.SignalName.Finished);
    }
}
