using Microsoft.Data.SqlClient;

namespace PhysicianAPI.Data
{
    public interface IDbConnectionFactory
    {
        SqlConnection CreateConnection();
    }
}
