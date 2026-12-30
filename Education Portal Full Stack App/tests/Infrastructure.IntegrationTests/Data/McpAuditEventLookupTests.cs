using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data.Lookups;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>The MCP audit events are stored as numbers, so each keeps its number and has a lookup row (ADR-008).</summary>
public class McpAuditEventLookupTests
{
    [TestCase(SecurityAuditEventType.McpTokenRejected, 100)]
    [TestCase(SecurityAuditEventType.McpAccessRefused, 101)]
    [TestCase(SecurityAuditEventType.McpToolCalled, 102)]
    public void ShouldKeepTheStoredNumber(SecurityAuditEventType eventType, int number)
    {
        ((int)eventType).ShouldBe(number);
        EnumLookupTables.Tables.ShouldContain("SecurityAuditEventTypes");
    }
}
