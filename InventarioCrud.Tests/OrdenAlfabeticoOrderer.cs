using Xunit.Abstractions;
using Xunit.Sdk;

namespace InventarioCrud.Tests;

public class OrdenAlfabeticoOrderer : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
    {
        return testCases.OrderBy(tc => tc.TestMethod.Method.Name, StringComparer.OrdinalIgnoreCase);
    }
}
