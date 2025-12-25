// ----------------------------------------------------------------------------------------
// <copyright file="OptionSpecificationCollection.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Diagnostics;
    using System.Globalization;
    using System.Reflection;

    /// <summary>
    ///    A collection of option specs.
    /// </summary>
    public class OptionSpecificationCollection : Collection<OptionSpecification>
    {
        /// <summary>
        /// Inserts an element into the <see cref="T:System.Collections.ObjectModel.Collection`1"/> at the specified index.
        /// </summary>
        /// <param name="index">The zero-based index at which <paramref name="item"/> should be inserted.</param>
        /// <param name="item">The object to insert.</param>
        protected override void InsertItem(int index, OptionSpecification item)
        {
            if (item == null)
            {
                throw new OptionSpecificationException("Specification passed to add is null");
            }

            if (Contains(item.OptionName))
            {
                throw new OptionSpecificationException(string.Format(CultureInfo.CurrentCulture, "Option {0} is specified twice", item.OptionName));
            }

            if (!String.IsNullOrEmpty(item.OptionAlias) && Contains(item.OptionAlias))
            {
                throw new OptionSpecificationException(string.Format(CultureInfo.CurrentCulture, "Option alias {0} is specified twice", item.OptionAlias));
            }

            base.InsertItem(index, item);
        }

        /// <summary>
        ///    Returns true if collection contains option.
        /// </summary>
        /// <param name="optionName">
        ///    Name of the option.
        /// </param>
        /// <returns>
        ///    True if the option is in the collection.
        /// </returns>
        public bool Contains(string optionName)
        {
            return this[optionName] != null;
        }

        /// <summary>
        ///    Used in debug code to assert that two collections
        ///    have disjoint set of options (no overlap)
        /// </summary>
        /// <param name="otherCollection">
        ///    Other collection to compare with.
        /// </param>
        /// <returns>
        ///    True if both collections are disjoint.  False if
        ///    there is overlap.
        /// </returns>
        public bool IsDisjoint(OptionSpecificationCollection otherCollection)
        {
            if (otherCollection == null)
            {
                throw new OptionSpecificationException("Collection specified is null");
            }

            foreach (OptionSpecification spec in Items)
            {
                if (otherCollection.Contains(spec.OptionName) || otherCollection.Contains(spec.OptionAlias))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Gets the <see cref="OptionSpecification"/> with the specified option name.
        /// </summary>
        /// <value>
        /// The <see cref="OptionSpecification"/>.
        /// </value>
        /// <param name="optionName">Name of the option.</param>
        /// <returns>The OptionSpecification with the specified option name.</returns>
        public OptionSpecification this[string optionName]
        {
            get
            {
                foreach (OptionSpecification spec in Items)
                {
                    if (String.Equals(spec.OptionName, optionName, StringComparison.OrdinalIgnoreCase) ||
                        String.Equals(spec.OptionAlias, optionName, StringComparison.OrdinalIgnoreCase))
                    {
                        return spec;
                    }
                }

                return null;
            }
        }

        /// <summary>
        ///    This gets a specification based on a partial option name.
        /// </summary>
        /// <param name="partialOptionName">
        ///    Partial option name.
        /// </param>
        /// <returns>
        ///    Returns the option specification that starts with the option name.
        /// </returns>
        public OptionSpecification[] GetPartial(string partialOptionName)
        {
            if (partialOptionName == null)
            {
                throw new OptionSpecificationException("Option name cannot be null");
            }

            List<OptionSpecification> returnSpecs = new List<OptionSpecification>();

            foreach (OptionSpecification spec in this.Items)
            {
                // This is not really partial. It checks either (fully) the option name or its alias.
                if (String.Equals(partialOptionName, spec.OptionName, StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(partialOptionName, spec.OptionAlias, StringComparison.OrdinalIgnoreCase))
                {
                    returnSpecs.Add(spec);
                }
            }

            return returnSpecs.ToArray();
        }

        /// <summary>
        ///    Loads the option collection from the specified type.
        /// </summary>
        /// <param name="type">
        ///    Type containing specification attributes.
        /// </param>
        public void LoadFromType(Type type)
        {
            if (type == null)
            {
                throw new OptionSpecificationException("Type passed to LoadFromType is null");
            }

            // Load options set on the class.
            object[] optionAttributes = type.GetCustomAttributes(typeof(OptionAttribute), true);

            foreach (OptionAttribute attribute in optionAttributes)
            {
                OptionSpecification spec = new OptionSpecification(attribute, null);
                Add(spec);
            }

            // Load options on any properties.
            foreach (PropertyInfo propertyInfo in type.GetProperties())
            {
                object[] propOptionAttributes = propertyInfo.GetCustomAttributes(typeof(OptionAttribute), true);

               if (propOptionAttributes.Length == 1)
                {
                    if (propertyInfo.GetSetMethod() == null && !typeof(IList).IsAssignableFrom(propertyInfo.PropertyType))
                    {
                        throw new OptionSpecificationException(
                            string.Format(CultureInfo.CurrentCulture, "The property '{0}' has no setter so it cannot be used as an option.", propertyInfo.Name));
                    }

                    OptionAttribute attribute = propOptionAttributes[0] as OptionAttribute;
                    Debug.Assert(attribute != null, "attribute != null");
                    OptionSpecification spec = new OptionSpecification(attribute, propertyInfo);
                    Add(spec);
                }
                else if (propOptionAttributes.Length == 0)
                {
                    // this has not been marked with a property so skip over it.
                }
                else
                {
                    throw new OptionSpecificationException(
                        string.Format(CultureInfo.CurrentCulture, "The property '{0}' has been marked with two or more options", propertyInfo.Name));
                }
            }
        }
    }
}
