using System;
using System.Reflection;
using Godot;

public static class ExtensionMethods
{
    public static object? SafeInvoke(this Delegate del, params object[] args){
        try
        {
            return del.DynamicInvoke(args);
        }
        catch (TargetInvocationException ex)
        {
            Exception innerError = ex.InnerException ?? ex;
            GD.PrintErr(innerError.Message);
            GD.PrintErr(innerError.StackTrace);
            
            throw innerError;
        }
        catch (Exception ex)
        {
            GD.PrintErr(ex.Message);
            throw;
        }
    }
}