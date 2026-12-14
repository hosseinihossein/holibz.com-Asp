using MongoDB.Bson;
using MongoDB.Driver;

namespace AspApp.Helpers;

public class BsonManager
{
    public async Task<BsonDocument?> GetFirstBsonDoc(
        IMongoCollection<BsonDocument> mongoCollection,
        Guid guid,
        string[]? projectItems = null
    )
    {
        var filter = Builders<BsonDocument>.Filter
        .Eq("_id", new BsonBinaryData(guid, GuidRepresentation.Standard));

        IFindFluent<BsonDocument, BsonDocument> findFluent = mongoCollection.Find(filter);

        if (projectItems is not null && projectItems.Length > 0)
        {
            ProjectionDefinition<BsonDocument>? projection = null;
            foreach (string item in projectItems)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    if (projection is null)
                    {
                        projection = Builders<BsonDocument>.Projection.Include(item);
                    }
                    else
                    {
                        projection = projection.Include(item);
                    }
                }
            }

            if (projection is not null)
            {
                findFluent = findFluent.Project<BsonDocument>(projection);
            }
        }

        return await findFluent.FirstOrDefaultAsync();
    }

    public async Task<BsonDocument?> GetFirstBsonDoc(
        IMongoCollection<BsonDocument> mongoCollection,
        Dictionary<string, object> conditions,
        string[]? projectItems = null
    )
    {
        List<FilterDefinition<BsonDocument>> filterList = [];
        foreach (var kv in conditions)
        {
            var bsonValue = SimpleTypesToBsonValue(kv.Value);
            if (bsonValue is not null)
            {
                filterList.Add(Builders<BsonDocument>.Filter.Eq(kv.Key, bsonValue));
            }
        }
        var filter = Builders<BsonDocument>.Filter.And(filterList);

        IFindFluent<BsonDocument, BsonDocument> findFluent = mongoCollection.Find(filter);

        if (projectItems is not null && projectItems.Length > 0)
        {
            ProjectionDefinition<BsonDocument>? projection = null;
            foreach (string item in projectItems)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    if (projection is null)
                    {
                        projection = Builders<BsonDocument>.Projection.Include(item);
                    }
                    else
                    {
                        projection = projection.Include(item);
                    }
                }
            }

            if (projection is not null)
            {
                findFluent = findFluent.Project<BsonDocument>(projection);
            }
        }

        return await findFluent.FirstOrDefaultAsync();
    }

    public async Task<List<BsonDocument>> GetAllBsonDoc(
        IMongoCollection<BsonDocument> mongoCollection,
        Dictionary<string, object> conditions,
        string[]? projectItems = null
    )
    {
        List<FilterDefinition<BsonDocument>> filterList = [];
        foreach (var kv in conditions)
        {
            var bsonValue = SimpleTypesToBsonValue(kv.Value);
            if (bsonValue is not null)
            {
                filterList.Add(Builders<BsonDocument>.Filter.Eq(kv.Key, bsonValue));
            }
        }
        var filter = Builders<BsonDocument>.Filter.And(filterList);

        IFindFluent<BsonDocument, BsonDocument> findFluent = mongoCollection.Find(filter);

        if (projectItems is not null && projectItems.Length > 0)
        {
            ProjectionDefinition<BsonDocument>? projection = null;
            foreach (string item in projectItems)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    if (projection is null)
                    {
                        projection = Builders<BsonDocument>.Projection.Include(item);
                    }
                    else
                    {
                        projection = projection.Include(item);
                    }
                }
            }

            if (projection is not null)
            {
                findFluent = findFluent.Project<BsonDocument>(projection);
            }
        }

        return await findFluent.ToListAsync();
    }


    public Dictionary<string, object?> BsonToDictionary(BsonDocument bsonDoc)
    {
        return bsonDoc.ToDictionary(
            bsonElement => bsonElement.Name,
            bsonElement => BsonValueToSimpleTypes(bsonElement.Value)
        );
    }
    public object? BsonValueToSimpleTypes(BsonValue bsonValue)
    {
        if (bsonValue is null || bsonValue.IsBsonNull || bsonValue.IsBsonUndefined)
        {
            return null;
        }

        return bsonValue.BsonType switch // switch is more faster than if else
        {
            BsonType.Boolean => bsonValue.AsBoolean,
            BsonType.DateTime => bsonValue.ToUniversalTime(),
            BsonType.Decimal128 => bsonValue.AsDecimal, // Note: throws OverflowException if outside C# decimal range
            BsonType.Double => bsonValue.AsDouble,
            BsonType.Int32 => bsonValue.AsInt32,
            BsonType.Int64 => bsonValue.AsInt64,
            BsonType.ObjectId => bsonValue.AsObjectId.ToString(),
            BsonType.String => bsonValue.AsString,
            BsonType.Binary => bsonValue.IsGuid ? bsonValue.AsGuid : bsonValue.AsBsonBinaryData.Bytes, // handles byte arrays
            BsonType.Document => BsonToDictionary(bsonValue.AsBsonDocument),
            BsonType.Array => bsonValue.AsBsonArray
                .Select(BsonValueToSimpleTypes)
                .ToArray(),
            _ => bsonValue.ToString() // Or new { } depending on how you want unknown types serialized
        };


        /*if (bsonValue.IsBoolean)
        {
            return bsonValue.AsBoolean;
        }
        else if (bsonValue.IsGuid)
        {
            return bsonValue.AsGuid;
        }
        else if (bsonValue.IsBsonDateTime)
        {
            return bsonValue.ToUniversalTime();
        }
        else if (bsonValue.IsBsonNull)
        {
            return null;
        }
        else if (bsonValue.IsDecimal128)
        {
            return bsonValue.AsDecimal;
        }
        else if (bsonValue.IsDouble)
        {
            return bsonValue.AsDouble;
        }
        else if (bsonValue.IsInt32)
        {
            return bsonValue.AsInt32;
        }
        else if (bsonValue.IsInt64)
        {
            return bsonValue.AsInt64;
        }
        else if (bsonValue.IsObjectId)
        {
            return bsonValue.ToString();
        }
        else if (bsonValue.IsString)
        {
            return bsonValue.ToString();
        }
        else if (bsonValue.IsBsonDocument)
        {
            return BsonToDictionary(bsonValue.AsBsonDocument);
        }
        else if (bsonValue.IsBsonArray)
        {
            return bsonValue.AsBsonArray.Select(BsonValueToSimpleTypes).ToArray();
        }
        return new { };*/
    }
    public BsonValue? SimpleTypesToBsonValue(object? obj)
    {
        return obj switch
        {
            null => BsonNull.Value,
            string s => new BsonString(s),
            int i => new BsonInt32(i),
            long l => new BsonInt64(l),
            bool b => BsonBoolean.Create(b),
            double d => new BsonDouble(d),
            decimal dec => new BsonDecimal128(dec),
            float f => new BsonDouble(f),
            DateTime dt => new BsonDateTime(dt),
            DateTimeOffset dto => new BsonDateTime(dto.UtcDateTime),
            Guid g => new BsonBinaryData(g, GuidRepresentation.Standard),
            byte[] bytes => new BsonBinaryData(bytes),
            ObjectId oid => new BsonObjectId(oid),

            // Recursively handle nested documents
            /*IDictionary<string, object?> dict => new BsonDocument(
                dict.Select(kvp => new BsonElement(kvp.Key, SimpleTypesToBsonValue(kvp.Value)))),

            // Recursively handle arrays/lists (must come AFTER string and byte[])
            IEnumerable<object?> enumerable => new BsonArray(
                enumerable.Select(SimpleTypesToBsonValue)),*/

            // Optional: fallback or throw if an unsupported custom object is passed
            _ => throw new NotSupportedException($"BsonManager.SimpleTypesToBsonValue: Unsupported type: {obj.GetType()}")
        };

        /*if (obj is null)
        {
            return null;
        }
        else if (obj is bool boolValue)
        {
            return new BsonBoolean(boolValue);
        }
        else if (obj is Guid guidValue)
        {
            return new BsonBinaryData(guidValue, GuidRepresentation.Standard);
        }
        else if (obj is DateTime dateTimeValue)
        {
            return new BsonDateTime(dateTimeValue);
        }
        else if (obj is decimal decimalValue)
        {
            return new BsonDecimal128(decimalValue);
        }
        else if (obj is double doubleValue)
        {
            return new BsonDouble(doubleValue);
        }
        else if (obj is Int64 int64Value)
        {
            return new BsonInt64(int64Value);
        }
        else if (obj is int intValue)
        {
            return new BsonInt32(intValue);
        }
        else if (obj is string stringValue)
        {
            return new BsonString(stringValue);
        }

        return null;*/
    }
}