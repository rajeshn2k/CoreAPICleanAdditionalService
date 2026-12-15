using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// EntityFrameworkBookRepository (this class) is the implementation of IEntityGenericRepository
    /// EntityFrameworkBookRepository (this class) is to provide a wrapper for EntityFrameworkGenericRepository for BOOK MODEL
    /// EntityFrameworkGenericRepository has all the actual LOGIC implementation
    /// EntityFrameworkBookRepository (this class)  ONLY should be used in DIRECTOR
    /// TO Do - SearchEntitiesAsync
    /// TO DO - UpdateManyAsync
    /// </summary>
    /// <param name="sqlDbContext"></param>
    public class EntityFrameworkBookRepository(DbContext sqlDbContext, ILogger<EntityFrameworkBookRepository> logger) :
        EntityFrameworkGenericRepository<Book>(sqlDbContext), IEntityGenericRepository<Book>
    {
        private readonly ILogger<EntityFrameworkBookRepository> logger = logger;

        public async Task<long> DeleteEntitiesAsync(CancellationToken cancellationToken)
        {
            return await DeleteAllAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> DeleteEntityByIdAsync(string entityId, CancellationToken cancellationToken)
        {
            return await DeleteAsync(book => book.Id == entityId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IEnumerable<Book>> SearchEntitiesAsync(string searchValue, CancellationToken cancellationToken)
        {
            searchValue = searchValue.ToLower();
            return await FindAllAsync(book => book.bookCategory.ToLower().Contains(searchValue) || book.bookName.ToLower().Contains(searchValue), cancellationToken).ConfigureAwait(false);
        }

        public async Task<IEnumerable<Book>> SearchEntitiesByForeignIdAsync(string personId, CancellationToken cancellationToken)
        {
            return await FindAllAsync(book => book.personId == personId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<Book> GetEntityByIdAsync(string entityId, CancellationToken cancellationToken)
        {
            return await FindOneAsync(book => book.Id == entityId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IEnumerable<Book>> GetEntitiesAsync(CancellationToken cancellationToken)
        {
            return await GetAllAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<Book> CreateEntityAsync(Book entity, CancellationToken cancellationToken)
        {
            try
            {
                entity.Id = string.IsNullOrEmpty(entity.Id) ? Guid.NewGuid().ToString() : entity.Id;
                entity.dateCreated = DateTime.Now;

                var result = await InsertAsync(entity, cancellationToken).ConfigureAwait(false);

                if (result > 0)
                    return entity;
                else
                {
                    logger.LogError("Un successfull data base action");
                    return null;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);
                return null;
            }
        }

        public async Task<IEnumerable<Book>> CreateEntitiesAsync(IEnumerable<Book> entityies, CancellationToken cancellationToken)
        {
            try
            {
                var entityiesCopy = entityies.ToList();

                foreach (Book book in entityiesCopy)
                {
                    book.Id = string.IsNullOrEmpty(book.Id) ? Guid.NewGuid().ToString() : book.Id;
                    book.dateCreated = DateTime.Now;
                }

                var result = await InsertManyAsync(entityiesCopy, cancellationToken).ConfigureAwait(false);

                if (result > 0)
                    return entityiesCopy;
                else
                {
                    logger.LogError("Un successfull data base action");
                    return null;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);
                return null;
            }
        }

        public async Task<long> UpdateAsync(string entityId, Book entity, CancellationToken cancellationToken)
        {
            try
            {
                var entityToBeUpdated = await GetEntityByIdAsync(entityId, cancellationToken).ConfigureAwait(false);

                if (entityToBeUpdated != null)
                {
                    entityToBeUpdated.dateCreated = DateTime.Now;
                    entityToBeUpdated.bookCategory = entity.bookCategory;
                    entityToBeUpdated.edition = entity.edition;
                    entityToBeUpdated.image = entity.image;
                    entityToBeUpdated.personId = entity.personId;
                    entityToBeUpdated.price = entity.price;
                    entityToBeUpdated.bookName = entity.bookName;

                    return await UpdateAsync(entityToBeUpdated, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    logger.LogError($"Un successfull data base action, Unable to find entity in database {entity.Id}");
                    return 0;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);
                return 0;
            }
        }

        public async Task<long> UpdateManyAsync(IEnumerable<string> entityIds, IEnumerable<Book> entityies, CancellationToken cancellationToken)
        {
            try
            {
                List<Book> entitiesToBeUpdated = new List<Book>();

                foreach (var entityId in entityIds)
                {
                    var entity = entityies.Where(b => b.Id == entityId).FirstOrDefault();

                    if (entity != null)
                    {
                        var entityToBeUpdated = await GetEntityByIdAsync(entityId, cancellationToken).ConfigureAwait(false);

                        if (entityToBeUpdated != null)
                        {
                            entityToBeUpdated.dateCreated = DateTime.Now;
                            entityToBeUpdated.bookCategory = entity.bookCategory;
                            entityToBeUpdated.edition = entity.edition;
                            entityToBeUpdated.image = entity.image;
                            entityToBeUpdated.personId = entity.personId;
                            entityToBeUpdated.price = entity.price;
                            entityToBeUpdated.bookName = entity.bookName;

                            entitiesToBeUpdated.Add(entityToBeUpdated);
                        }
                        else
                        {
                            logger.LogError($"Un successfull data base action, Unable to find entity in database {entity.Id}");
                        }
                    }
                }

                if (entitiesToBeUpdated.Count > 0)
                {
                    return await UpdateManyAsync(entitiesToBeUpdated, cancellationToken).ConfigureAwait(false);
                }

                return 0;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);
                return 0;
            }
        }
    }
}
