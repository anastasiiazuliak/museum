using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Museum.Data.Interfaces
{
    public interface IEntity<TId>
    {
        TId Id { get; }
    }
}
