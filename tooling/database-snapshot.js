const crypto = require('crypto');
const source = db.getSiblingDB('massage_project');
const sha = value => crypto.createHash('sha256').update(value).digest('hex');
const collections = source.getCollectionInfos().sort((a,b) => a.name.localeCompare(b.name));
if (collections.some(c => c.type !== 'collection')) throw new Error('Only ordinary collections are supported');
const result = collections.map(info => {
    const collection = source.getCollection(info.name);
    const hash = crypto.createHash('sha256');
    let count = 0;
    collection.find({}).sort({_id:1}).forEach(doc => { hash.update(EJSON.stringify(doc, {relaxed:false}) + '\n'); count++; });
    const indexes = collection.getIndexes().map(index => {
        const {v, ns, ...definition} = index;
        return definition;
    }).sort((a,b) => a.name.localeCompare(b.name));
    return {name:info.name, documents:count, dataSha256:hash.digest('hex'), indexesSha256:sha(EJSON.stringify(indexes, {relaxed:false})), optionsSha256:sha(EJSON.stringify(info.options, {relaxed:false}))};
});
print(JSON.stringify(result));
