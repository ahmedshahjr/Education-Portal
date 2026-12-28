using EducationPortal.Application.HrPayroll.Common;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The generic bank transfer CSV (EDP-59): one line per staff member, and cells that a spreadsheet would read as formulas are neutralised.</summary>
public class PayrollBankCsvTests
{
    [Test]
    public void ShouldWriteOneQuotedLinePerTransferUnderTheHeader()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var csv = PayrollBankCsv.Build([new PayrollBankTransfer(id, "Ali, Jr", "PK36SCBL0000001123456702", 1234.5m)], new DateOnly(2027, 2, 1));

        csv.ShouldBe(
            "Staff id,Staff name,IBAN,Amount,Billing month,Reference\r\n" +
            "11111111-1111-1111-1111-111111111111,\"Ali, Jr\",PK36SCBL0000001123456702,1234.50,2027-02,Payroll 2027-02\r\n");
    }

    [Test]
    public void ShouldNeutraliseACellThatStartsLikeAFormula()
    {
        PayrollBankCsv.Cell("=HYPERLINK(\"x\")").ShouldBe("\"'=HYPERLINK(\"\"x\"\")\"");
        PayrollBankCsv.Cell("+1").ShouldBe("'+1");
        PayrollBankCsv.Cell("-2").ShouldBe("'-2");
        PayrollBankCsv.Cell("@cmd").ShouldBe("'@cmd");
    }
}
