using System;
using System.Threading.Tasks;
namespace MobileGameFramework.Services {
    public sealed class IapValidationDecision {
        public IapVerificationResult result;
        public bool awaitingServer;
    }
    public static class IapValidationPolicy {
        public static async Task<IapValidationDecision> Verify(IapValidationMode mode, Func<Task<IapVerificationResult>> server, Func<IapVerificationResult> local) {
            if (!Enum.IsDefined(typeof(IapValidationMode), mode)) throw new InvalidOperationException("검증 방식 오류");
            if (mode == IapValidationMode.LocalOnly) return new IapValidationDecision { result = local() };
            try { return new IapValidationDecision { result = await server() }; }
            catch (IapServerUnavailableException) when (mode == IapValidationMode.ServerWithLocalFallback) {
                return new IapValidationDecision { result = local(), awaitingServer = true };
            }
        }
    }
}
