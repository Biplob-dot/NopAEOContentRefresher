using System.Collections.Generic;
using System.Threading.Tasks;
using Nop.Core.Domain.Catalog;

namespace Nop.Services.Catalog
{
    /// <summary>
    /// Defines the contract for feature-related operations.
    /// Any class that wants to be "the feature service" must implement this.
    /// </summary>
    public interface IFeatureService
    {
        /// <summary>
        /// Gets all features
        /// </summary>
        Task<IList<Feature>> GetAllFeaturesAsync();

        /// <summary>
        /// Gets a feature by its ID
        /// </summary>
        Task<Feature> GetFeatureByIdAsync(int featureId);

        /// <summary>
        /// Inserts a new feature
        /// </summary>
        Task InsertFeatureAsync(Feature feature);

        /// <summary>
        /// Updates an existing feature
        /// </summary>
        Task UpdateFeatureAsync(Feature feature);

        /// <summary>
        /// Deletes a feature
        /// </summary>
        Task DeleteFeatureAsync(Feature feature);

        /// <summary>
        /// Gets all features assigned to a product
        /// </summary>
        Task<IList<Feature>> GetFeaturesByProductIdAsync(int productId);

        /// <summary>
        /// Assigns a feature to a product
        /// </summary>
        Task InsertProductFeatureMappingAsync(ProductFeatureMapping mapping);

        /// <summary>
        /// Removes all feature assignments for a product
        /// (used before re-saving the full selection)
        /// </summary>
        Task DeleteProductFeatureMappingsByProductIdAsync(int productId);
    }
}