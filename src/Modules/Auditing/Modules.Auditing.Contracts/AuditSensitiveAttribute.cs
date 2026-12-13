namespace GhaylGeo.Modules.Auditing.Contracts;

/// <summary>Retain the fact of a change while masking both values in the entity audit.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditSensitiveAttribute : Attribute;
