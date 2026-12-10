using SqlSugar;
using System.Linq.Expressions;
using Tools.Framework.Exceptions;

namespace Tools.Framework.DB
{
    public interface IRepository<TEntity> where TEntity : class, new()
    {
        /// <summary>
        /// 获取所有实体
        /// </summary>
        /// <returns></returns>
        Task<List<TEntity>> GetAllAsync();

        /// <summary>
        /// 根据ID获取实体
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<TEntity> GetByIdAsync(object id);

        /// <summary>
        /// 根据条件查询实体列表
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        Task<List<TEntity>> GetListAsync(Expression<Func<TEntity, bool>> whereExpression);

        /// <summary>
        /// 根据条件查询单个实体
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        Task<TEntity> GetSingleAsync(Expression<Func<TEntity, bool>> whereExpression);

        /// <summary>
        /// 插入单个实体
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        Task<bool> AddAsync(TEntity entity);

        /// <summary>
        /// 批量插入实体
        /// </summary>
        /// <param name="entities"></param>
        /// <returns></returns>
        Task<int> AddRangeAsync(List<TEntity> entities);

        /// <summary>
        /// 更新单个实体
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        Task<bool> UpdateAsync(TEntity entity);

        /// <summary>
        /// 根据实体ID删除
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<bool> DeleteAsync(object id);

        /// <summary>
        /// 根据条件删除
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        Task<bool> DeleteAsync(Expression<Func<TEntity, bool>> whereExpression);
    }

    public abstract class BaseSqlMethodsRepository<TEntity> : IRepository<TEntity> where TEntity : class, new()
    {
        protected readonly ISqlSugarClient db; // 注入 SqlSugarClient 实例

        public BaseSqlMethodsRepository(ISqlSugarClient db)
        {
            this.db = db;
        }

        /// <summary>
        /// 获取所有实体
        /// </summary>
        /// <returns></returns>
        public virtual async Task<List<TEntity>> GetAllAsync()
        {
            try
            {
                return await db.Queryable<TEntity>().ToListAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 根据ID获取实体
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual async Task<TEntity> GetByIdAsync(object id)
        {
            try
            {
                return await db.Queryable<TEntity>().In(id).FirstAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 根据条件查询实体列表
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        public virtual async Task<List<TEntity>> GetListAsync(Expression<Func<TEntity, bool>> whereExpression)
        {
            try
            {
                return await db.Queryable<TEntity>().Where(whereExpression).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 根据条件查询单个实体
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        public virtual async Task<TEntity> GetSingleAsync(Expression<Func<TEntity, bool>> whereExpression)
        {
            try
            {
                return await db.Queryable<TEntity>().Where(whereExpression).FirstAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 插入单个实体
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public virtual async Task<bool> AddAsync(TEntity entity)
        {
            try
            {
                return await db.Insertable(entity).ExecuteReturnIdentityAsync() > 0; // 返回自增ID
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 批量插入实体
        /// </summary>
        /// <param name="entities"></param>
        /// <returns></returns>
        public virtual async Task<int> AddRangeAsync(List<TEntity> entities)
        {
            try
            {
                return await db.Insertable(entities).ExecuteCommandAsync(); // 返回影响行数
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 更新单个实体
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public virtual async Task<bool> UpdateAsync(TEntity entity)
        {
            try
            {
                return await db.Updateable(entity).ExecuteCommandHasChangeAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 根据实体ID删除
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual async Task<bool> DeleteAsync(object id)
        {
            try
            {
                return await db.Deleteable<TEntity>().In(id).ExecuteCommandAsync() > 0;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        /// <summary>
        /// 根据条件删除
        /// </summary>
        /// <param name="whereExpression"></param>
        /// <returns></returns>
        public virtual async Task<bool> DeleteAsync(Expression<Func<TEntity, bool>> whereExpression)
        {
            try
            {
                return await db.Deleteable<TEntity>().Where(whereExpression).ExecuteCommandAsync() > 0;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }
    }
}