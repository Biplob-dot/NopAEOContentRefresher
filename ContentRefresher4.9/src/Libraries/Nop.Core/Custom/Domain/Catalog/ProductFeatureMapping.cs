using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nop.Core.Domain.Catalog
{
    /// <summary>
    /// Represents the many-to-many mapping between a product and a feature
    /// </summary>
    public class ProductFeatureMapping : BaseEntity
    {
        /// <summary>
        /// Gets or sets the product identifier
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Gets or sets the feature identifier
        /// </summary>
        public int FeatureId { get; set; }
    }
}
