namespace MerajAndisheh.Core.Services;

/// <summary>یک سطر از درختِ مسطح‌شده: خود موضوع و عمق آن (ریشه = ۰).</summary>
public sealed record TopicTreeEntry(TopicNode Node, int Depth);
