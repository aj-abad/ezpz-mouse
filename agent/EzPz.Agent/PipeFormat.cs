using System.Text.Json;

namespace EzPz.Agent;

/// <summary>What a client needs to reach the agent, apart from its types, so the <c>ezpz</c> command can share it.</summary>
public static partial class Protocol
{
    public const string PipeName = "ezpz-agent";

    /// <summary>Rose folders nest as deep as people like, each a few levels of JSON, so the usual limit of 64 is raised.</summary>
    public const int MaxDepth = 512;

    public static readonly JsonDocumentOptions Document = new() { MaxDepth = MaxDepth };
}
