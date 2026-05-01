// MongoDB init script: users and project contents collections

// Create 'users' collection with example schema validation
use('massage_project');
db.createCollection('users', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['username', 'email', 'password'],
      properties: {
        username: { bsonType: 'string', description: 'must be a string and is required' },
        email: { bsonType: 'string', pattern: '^.+@.+$', description: 'must be a valid email and is required' },
        password: { bsonType: 'string', description: 'must be a string and is required' },
        createdAt: { bsonType: 'date', description: 'user creation date' }
      }
    }
  }
});

// Create 'contents' collection for project-related data
// Example: massage services, articles, etc.
db.createCollection('contents', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['type', 'title', 'data'],
      properties: {
        type: { bsonType: 'string', description: 'content type (e.g., service, article)' },
        title: { bsonType: 'string', description: 'title of the content' },
        data: { bsonType: 'object', description: 'content data (flexible structure)' },
        createdAt: { bsonType: 'date', description: 'content creation date' }
      }
    }
  }
});
