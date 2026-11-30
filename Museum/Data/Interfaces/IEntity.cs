using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Museum.Data.Interfaces
{
    internal interface IEntity<TId>
    {
        TId Id { get; }
    }
}
