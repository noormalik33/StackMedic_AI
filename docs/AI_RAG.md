# Diagnostics and retrieval

1. An owned failed run supplies status, timing and sanitized request context. Incident creation can enqueue a diagnostic job.
2. The worker obtains evidence and approved knowledge through Infrastructure/AI and Infrastructure/RAG. DocumentIndexer creates searchable chunks and embeddings. The retrieval service uses compatible vectors and text evidence.
3. Semantic Kernel coordinates Gemini generation. The report records analysis and source references. Review the proposed cause against server logs before acting.
4. Suggestions from the assistant are separate from execution. A Developer chooses an approved endpoint to run.

Configure AI:ApiKey, AI:ModelId and AI:EmbeddingModel in the API secret store. Check the configured model against existing vector provenance before indexing. The default dataset is KnowledgeBase/Datasets/api_error_knowledge.json. Review title and source URL matches first. Admin can submit knowledge and request indexing for a specific document. Avoid bulk indexing on an already populated database.

## Evidence

Phase 8B added 15 missing pairs after a locked recheck. The resulting 22 approved documents and 22 chunks had finite nonzero vectors, no missing pairs and no duplicate pairs. Seven legacy embeddings had unknown provenance. Keep those documents discoverable by title and avoid assuming vector compatibility.

Live generation on synthetic HTTP 503 evidence returned three links to approved documents. A second request produced five GET ideas. Source membership was checked. Citation relevance and ranking accuracy have no measured score. Phase 8D reused those results, with no new model request required. See [testing](TESTING_REPORT.md).
