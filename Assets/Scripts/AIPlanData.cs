using System;

[Serializable]
public class PlanRequest
{
    public string question;
    public string snapshot;
}

[Serializable]
public class PlanResponse
{
    public bool ok;
    public string question;
    public string model;
    public PlanData plan;
    public ValidationEntry[] validation;
    public string error;
    public ToolCallEntry[] tool_calls;
    public string[] security_flags;
    public int latency_ms;
}

[Serializable]
public class PlanData
{
    public string summary;
    public PlanAction[] actions;
}

[Serializable]
public class PlanAction
{
    public string type;
    public string unit_type;
    public int count;
    public string building_type;
    public string resource;
    public string tech;
    public int target_id;
    public string reason;
}

[Serializable]
public class ValidationEntry
{
    public bool valid;
    public string problem;
}

[Serializable]
public class ToolCallEntry
{
    public string tool;
    public int ms;
}

[Serializable]
public class DecisionLog
{
    public string time;
    public string question;
    public string decision;
    public string[] results;
}
