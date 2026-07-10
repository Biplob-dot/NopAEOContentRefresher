using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core.Domain.Catalog;
using Nop.Data;

namespace Nop.Services.Catalog
{
    /// <summary>
    /// The actual implementation of IFeatureService.
    /// This is what runs when a controller calls the service.
    /// </summary>
    public class FeatureService : IFeatureService
    {
        #region Fields

        private readonly IRepository<Feature> _featureRepository;
        private readonly IRepository<ProductFeatureMapping> _productFeatureMappingRepository;

        #endregion

        #region Constructor

        public FeatureService(
            IRepository<Feature> featureRepository,
            IRepository<ProductFeatureMapping> productFeatureMappingRepository)
        {
            _featureRepository = featureRepository;
            _productFeatureMappingRepository = productFeatureMappingRepository;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Gets all features, ordered by name
        /// </summary>
        public virtual async Task<IList<Feature>> GetAllFeaturesAsync()
        {
            return await _featureRepository.GetAllAsync(query =>
            {
                return from f in query
                       orderby f.Name
                       select f;
            });
        }

        /// <summary>
        /// Gets a single feature by ID. Returns null if not found.
        /// </summary>
        public virtual async Task<Feature> GetFeatureByIdAsync(int featureId)
        {
            return await _featureRepository.GetByIdAsync(featureId);
        }

        /// <summary>
        /// Inserts a new feature into the database
        /// </summary>
        public virtual async Task InsertFeatureAsync(Feature feature)
        {
            await _featureRepository.InsertAsync(feature);
        }

        /// <summary>
        /// Updates an existing feature in the database
        /// </summary>
        public virtual async Task UpdateFeatureAsync(Feature feature)
        {
            await _featureRepository.UpdateAsync(feature);
        }

        /// <summary>
        /// Deletes a feature from the database
        /// </summary>
        public virtual async Task DeleteFeatureAsync(Feature feature)
        {
            await _featureRepository.DeleteAsync(feature);
        }

        /// <summary>
        /// Gets all features assigned to a specific product
        /// by joining through the mapping table
        /// </summary>
        public virtual async Task<IList<Feature>> GetFeaturesByProductIdAsync(int productId)
        {
            var query = from f in _featureRepository.Table
                        join pfm in _productFeatureMappingRepository.Table
                            on f.Id equals pfm.FeatureId
                        where pfm.ProductId == productId
                        orderby f.Name
                        select f;

            return await query.ToListAsync();
        }

        /// <summary>
        /// Creates a new product-feature assignment
        /// </summary>
        public virtual async Task InsertProductFeatureMappingAsync(ProductFeatureMapping mapping)
        {
            await _productFeatureMappingRepository.InsertAsync(mapping);
        }

        /// <summary>
        /// Removes all feature assignments for a product.
        /// We do this before re-saving so we don't get duplicates.
        /// </summary>
        public virtual async Task DeleteProductFeatureMappingsByProductIdAsync(int productId)
        {
            var mappings = await _productFeatureMappingRepository.GetAllAsync(query =>
                query.Where(m => m.ProductId == productId));

            await _productFeatureMappingRepository.DeleteAsync(mappings);
        }

        #endregion
    }
}