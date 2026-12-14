using UnityEngine;
using System;

//States
public enum NodeState { Running, Success, Failure }

public abstract class BTNode
{
    public abstract NodeState Tick();
}

//Sequence
public class Sequence : BTNode
{
    BTNode[] children;

    //parameters
    public Sequence(params BTNode[] children)
    {
        this.children = children;
    }

    public override NodeState Tick()
    {
        foreach (BTNode child in children)
        {
            NodeState result = child.Tick();

            //failure
            if (result == NodeState.Failure) return NodeState.Failure;

            //running
            if (result == NodeState.Running) return NodeState.Running;

        }
        //success
        return NodeState.Success;
    }
}

//Selector
public class Selector : BTNode
{
    BTNode[] children;

    public Selector(params BTNode[] children)
    {
        this.children = children;
    }

    public override NodeState Tick()
    {
        foreach (BTNode child in children)
        {
            NodeState result = child.Tick();

            //success, return success
            if (result == NodeState.Success) return NodeState.Success;

            //running, return running
            if (result == NodeState.Running) return NodeState.Running;
        }

        //failure, rerun
        return NodeState.Failure;
    }
}

//Condition
public class Condition : BTNode
{
    //yes/no question
    Func<bool> check;

    public Condition(Func<bool> check)
    {
        this.check = check;
    }

    public override NodeState Tick()
    {
        //ask the question
        if (check())          
        {
            //yes
            return NodeState.Success;
        }
        //no
        return NodeState.Failure;
    }
}

//Action node
public class ActionNode : BTNode
{
    //the thing to do
    Func<NodeState> action;

    public ActionNode(Func<NodeState> action)
    {
        this.action = action;
    }

    public override NodeState Tick()
    {
        //calling stored function and returning
        return action();
    }
}