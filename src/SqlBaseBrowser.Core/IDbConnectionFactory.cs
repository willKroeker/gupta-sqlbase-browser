using System.Data.Common;

namespace SqlBaseBrowser.Core;

/// <summary>Erzeugt neue, noch nicht geöffnete Datenbankverbindungen.</summary>
public interface IDbConnectionFactory
{
    DbConnection CreateConnection();
}
