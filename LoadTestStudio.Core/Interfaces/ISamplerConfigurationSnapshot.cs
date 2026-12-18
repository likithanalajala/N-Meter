
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Core.Interfaces;

public interface ISamplerConfigurationSnapshot
{
    TestElement CreateSnapshot();
}