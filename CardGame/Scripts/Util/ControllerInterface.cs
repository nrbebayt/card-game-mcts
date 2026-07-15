using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;


public class ControllerInformation
{
    public ControllerInterface _key = new ControllerBlocker();
    public bool _isActive;
    
    
    public ControllerInformation(ControllerInterface key){
        _key = key;
        _isActive = true;
    }
}

public interface ControllerInterface
{
    //Input Map constants
    public const string CONFIRM = "confirm";
    public const string CANCEL = "cancel";
    public const string CTRL = "ctrl";
    public const string UP = "up";
    public const string DOWN = "down";
    public const string LEFT = "left";
    public const string RIGHT = "right";
    public const string LEFT_CLICK = "leftClick";
    public const string RIGHT_CLICK = "rightClick";

    private static List<ControllerInformation> _controllerStack = new ();

    public static ulong _lastInputTimeStamp;
    public static bool _blockAllInputs = false;
    
    public bool IsActionJustPressed(string from) {
        if (!CheckInputAllowed()){
            return false;
        }
        
        if(Input.IsActionJustPressed(from)) {
            if (CheckTimeSinceLastInput(50)){
                return true;
            }
        };
        return false;
    }
    
    public Vector2 GetMousePosition()
    {
        return Util.Instance.GetGlobalMousePosition();
    }
    
    private bool CheckTimeSinceLastInput(ulong howLong = 100) {
        if (Time.GetTicksMsec() - _lastInputTimeStamp < howLong) {
            return false;
        }
        _lastInputTimeStamp = Time.GetTicksMsec();
        return true;
    }

    private bool CheckInputAllowed(){
        if (_blockAllInputs) return false;
        
        if (_controllerStack.Count == 0) return false;
        if (_controllerStack.Last()._key != this) return false;
        if (_controllerStack.Last()._isActive == false) return false;

        return true;
    }

    public static ControllerInformation Get(ControllerInterface key, out ControllerInformation value){
        foreach (var controllerInformation in _controllerStack){
            if (controllerInformation._key == key){
                value = controllerInformation;
                return controllerInformation;
            }
        }
        
        value = null;
        return null;
    }
    
    public static ControllerInformation Get(ControllerInterface key){
        foreach (var controllerInformation in _controllerStack){
            if (controllerInformation._key == key){
                return controllerInformation;
            }
        }
        
        return null;
    }

    public void PushStack(){
        if (Get(this) != null){
            return;
        }
        _controllerStack.Add(new ControllerInformation(this));
    }
    
    public void RemoveFromStack(){
        if (Get(this, out var value) != null){
            _controllerStack.Remove(value);
        }
    }
}
