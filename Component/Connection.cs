using System;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using YTMT_GIFT.Component;
    
namespace YTMT_GIFT.Component
{
    public class Connection
    {
        private readonly string _connectionString;
        private readonly IConfiguration _configuration;


        public Connection(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("dbConnect")
                ?? throw new InvalidOperationException("Connection string 'dbConnect' not found.");

            _configuration = configuration;

        }

        public async Task<List<T>> ExecuteListAsync<T>(
            string sqlText,
            Func<SqlDataReader, T> mapRow,
            Dictionary<string, object?>? parameters = null,
            CommandType commandType = CommandType.Text,
            int timeoutSeconds = 30)
        {
            var resultList = new List<T>();

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sqlText, conn))
            {

                cmd.CommandType = commandType;
                cmd.CommandTimeout = timeoutSeconds;

                if (parameters != null)
                {
                    foreach (var param in parameters)
                    {
                        cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                    }
                }

                try
                {
                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync()) 
                        {
                            resultList.Add(mapRow(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    // await IndexBuilder.PostLogs("ExecuteListAsync<" + typeof(T).Name + ">", ex.Message + Environment.NewLine + ex.StackTrace, 0, _configuration);
                    System.Diagnostics.Debug.WriteLine($"[SqlHelper Error]: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine(ex.StackTrace);
                }
            }

            return resultList;

        }

        public async Task<bool> ExecuteSql(string strsql, bool rst, List<SqlParameter> param)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand sqlcmd = new SqlCommand(strsql, conn, tran))
                        {
                            sqlcmd.Parameters.Clear();

                            if (param != null && param.Count > 0)
                                sqlcmd.Parameters.AddRange(param.ToArray());

                            await sqlcmd.ExecuteNonQueryAsync();
                        }

                        tran.Commit();
                        rst = true;
                    }
                    catch (SqlException sql)
                    {
                        tran.Rollback();
                        // await IndexBuilder.PostLogs("ExecuteSql", sql.Message + Environment.NewLine + sql.StackTrace, 0, _configuration);
    
                        System.Diagnostics.Debug.WriteLine(sql.Message);
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        // await IndexBuilder.PostLogs("ExecuteSql", ex.Message + Environment.NewLine + ex.StackTrace, 0, _configuration);
                        System.Diagnostics.Debug.WriteLine(ex.Message);
                    }
                }
            }
            return rst;
        }

            public async Task<int> ExecuteScalarAsync(string strsql, List<SqlParameter> param )
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (SqlTransaction trans = conn.BeginTransaction()) {
                        try
                        {
                        
                                using (SqlCommand sqlcmd = new SqlCommand(strsql, conn,trans))
                                {
                                    if (param != null && param.Count > 0)
                                        sqlcmd.Parameters.AddRange(param.ToArray());

                                    object result = await sqlcmd.ExecuteScalarAsync() ?? 0;
                                    trans.Commit();
                                    return Convert.ToInt32(result);
                                }
                    
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
            }

        public  async Task<int> ExecuteScalarSql(IConfiguration configuration, string sql, List<SqlParameter> param)
        {
            // ⚠️ ใช้ชื่อ connection string เดียวกับที่ class Connection ใช้
            // var connStr = configuration.GetConnectionString("DefaultConnection");

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tran = (SqlTransaction)await conn.BeginTransactionAsync();
            try
            {
                await using var cmd = new SqlCommand(sql, conn, tran);
                cmd.Parameters.AddRange(param.ToArray());
                var obj = await cmd.ExecuteScalarAsync();
                await tran.CommitAsync();
                return (obj == null || obj == DBNull.Value) ? 0 : Convert.ToInt32(obj);
            }
            catch
            {
                await tran.RollbackAsync();   // ถ้า insert ตัวไหนพัง จะ rollback ทั้งก้อน
                throw;
            }
        }

        public  async Task<DataTable> QuerySql(string sql, Dictionary<string, object?> param, IConfiguration configuration)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new SqlCommand(sql, conn);
            foreach (var p in param) cmd.Parameters.AddWithValue(p.Key, p.Value ?? DBNull.Value);
            await using var reader = await cmd.ExecuteReaderAsync();
            var dt = new DataTable();
            dt.Load(reader);
            return dt;
        }

        public async Task<DataTable> QueryTable(string sql, List<SqlParameter> param)
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddRange(param.ToArray());
            await using var rd = await cmd.ExecuteReaderAsync();
            var dt = new DataTable();
            dt.Load(rd);
            return dt;
        }


        public string DataCols(SqlDataReader dr, string cols)
        {
            string? data = "";
            try
            {
                data = dr[cols].ToString();
            }
            catch (Exception) { data = ""; }
            return data?.Trim() ?? "";
        }




    }
}
