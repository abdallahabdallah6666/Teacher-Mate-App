using System;
using System.Collections.Generic;

namespace Teacher_companion.Services;

public record SessionInfo(string Domain, string Competence);

public static class SessionCompetencyProvider
{
    private static readonly Dictionary<string, SessionInfo> _sessions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["I listen & repeat"] = new(
            "Oral Comprehension/Oral production",
            "Comprehend oral messages and identify the meaning of words in familiar context using paralinguistic features."
        ),
        ["I read & discover"] = new(
            "Written Comprehension",
            "Decode symbols, read simple messages of about 30 words and understand the meaning of words and structures using graphemic/phonemic knowledge and visuals."
        ),
        ["I read & write"] = new(
            "Written production",
            "Write letters, words and simple sentences using correct handwriting and punctuation."
        ),
        ["I play roles"] = new(
            "Oral production",
            "Interact orally in communicative situations related to the learner’s daily concern and interests using simple words and expressions."
        ),
        ["I read & enjoy"] = new(
            "Written Comprehension",
            "Decode symbols, read simple messages of about 40 words and understand the meaning of words and sentences using reading basics and the decoding strategies."
        ),
        ["I get ready"] = new(
            "Oral comprehension / Written production / written comprehention",
            "Interpret oral messages in communicative situations related to the learner’s immediate environment / Transfer notes into a message of about 20 words/ Decode a short simple message of about 40 words and understand its meaning."
        ),
        ["I listen & interact"] = new(
            "oral comprehention / oral production",
            "Interpret oral messages in communicative situations related to the learner’s immediate environment / Interact orally in communicative situations related to the learner’s immediate environment."
        ),
        ["I listen & discover"] = new(
            "oral comprehension/oral production",
            "Interpret oral messages in communicative situations related to the learner’s immediate environment / Interact orally in communicative situations related to the learner’s immediate environment."
        ),
        ["I read & understand"] = new(
            "oral comprehension / oral production",
            "Decode a short simple message of about 40 words and understand its meaning using reading skills/ Interact orally in communicative situations related to the learner’s immediate environment."
        ),
        ["I learn to write"] = new(
            "written production/Written comprehension",
            "Transfer notes into a message of about 10 words related to the learner’s immediate environment using writing mechanics. / Decode a short simple message of about 20 words and understand its meaning using reading skills."
        ),
        ["I write"] = new(
            "Written productiin / written comprehension",
            "Transfer notes into a message of about 10 words related to the learner’s immediate environment using writing mechanics. / Decode a short simple message of about 20 words and understand its meaning using reading skills."
        ),
        ["I check my progress"] = new(
            "oral comprehension / written production / written comprehension",
            "Interpret oral messages in communicative situations related to the learner’s immediate environment / Transfer notes into a message of about 20 words/ Decode a short simple message of about 40 words and understand its meaning."
        ),
        ["I learn & enjoy"] = new(
            "written coprehension / orla comprehension",
            "Decode a short simple message of about 20 words and understand its meaning using reading skills/ Interpret oral messages in communicative situations related to the learner’s immediate environment using paralinguistic features."
        )
    };

    public static (string Domain, string Competence)? GetDetails(string sessionName)
    {
        if (string.IsNullOrWhiteSpace(sessionName))
            return null;

        if (_sessions.TryGetValue(sessionName.Trim(), out var info))
        {
            return (info.Domain, info.Competence);
        }

        return null;
    }
}