using System.Collections.Generic;
using Xunit;

namespace Kokenz.Test.Helpers;

[CollectionDefinition("WalletReconcileEnabled", DisableParallelization = true)]
public sealed class WalletReconcileEnabledCollection : ICollectionFixture<WalletReconcileEnabledFixture>
{
}

public sealed class WalletReconcileEnabledFixture : TestFixture
{
    protected override IReadOnlyDictionary<string, string?> WebAppOverrides =>
        new Dictionary<string, string?>
        {
            ["Wallet:Maintenance:ReconcileBalanceEnabled"] = "true"
        };
}
