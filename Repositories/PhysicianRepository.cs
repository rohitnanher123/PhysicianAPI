using Dapper;
using PhysicianAPI.Data;
using PhysicianAPI.Models;

namespace PhysicianAPI.Repositories
{
    public class PhysicianRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        public PhysicianRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<Physician>> GetAllAsync()
        {
            const string sql = """
                            SELECT Id, FullName, Specialty, Email,
                                   YearsOfExperience, CreatedAt
                            FROM Physicians;

                            """;

            await using var connection = 
                _connectionFactory.CreateConnection();

            var physicians = await connection.QueryAsync<Physician>(sql);
            return physicians.ToList();
        }

        public async Task<Physician> CreateAsync(Physician physician)
        {
            const string sql = """
        INSERT INTO Physicians
            (FullName, Specialty, Email, YearsOfExperience)
        OUTPUT INSERTED.Id,
               INSERTED.FullName,
               INSERTED.Specialty,
               INSERTED.Email,
               INSERTED.YearsOfExperience,
               INSERTED.CreatedAt
        VALUES
            (@FullName, @Specialty, @Email, @YearsOfExperience);
        """;

            await using var connection = _connectionFactory.CreateConnection();

            var createdPhysician = await connection.QuerySingleOrDefaultAsync<Physician>(sql, physician);
            return createdPhysician;
        }


        public async Task<Physician?> GetByIdAsync(int id)
        {
            const string sql = """
                    SELECT Id, FullName, Specialty, Email,
                            YearsOfExperience, CreatedAt
                     FROM Physicians
                     WHERE Id = @Id;
                """;

            await using var connection = 
                _connectionFactory.CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<Physician>(
                             sql,
                             new { Id = id });
        }


        public async Task<bool> UpdateAsync(Physician physician)
        {
            const string sql = """
        UPDATE Physicians
        SET FullName = @FullName,
            Specialty = @Specialty,
            Email = @Email,
            YearsOfExperience = @YearsOfExperience
        WHERE Id = @Id;
        """;

            await using var connection =
                _connectionFactory.CreateConnection();

            var rowsAffected = await connection.ExecuteAsync(sql, physician);

            return rowsAffected > 0;
        }


        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = """
        DELETE FROM Physicians
        WHERE Id = @Id;
        """;

            await using var connection =
                _connectionFactory.CreateConnection();

            var rowsAffected = await connection.ExecuteAsync(
                sql, new { Id = id });

            return rowsAffected > 0;
        }


    }
}
