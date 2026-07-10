using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nop.Core.Domain.Catalog
{
    /// <summary>
    /// Represents a product feature (admin-managed label assigned to products)
    /// </summary>
    public class Feature : BaseEntity
    {
        /// <summary>
        /// Gets or sets the name of the feature
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the description of the feature
        /// </summary>
        public string Description { get; set; }
    }
}
