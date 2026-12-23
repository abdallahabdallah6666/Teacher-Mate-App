using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Teacher_companion.Services;

public record SessionInfo(string Domain, string Competence);

public static class SessionCompetencyProvider
{
	private static readonly object _noticeLock = new();
	private static DateTime _lastNoticeUtc = DateTime.MinValue;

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

	public static (string Domain, string Competence)? GetDetails(string sessionName, bool notifyIfMissing = false)
	{
		if (string.IsNullOrWhiteSpace(sessionName))
			return null;

		string trimmed = sessionName.Trim();
		if (_sessions.TryGetValue(trimmed, out var info))
		{
			return (info.Domain, info.Competence);
		}

		Debug.WriteLine($"[SessionCompetencyProvider] Unknown session name: '{trimmed}'");
		if (notifyIfMissing)
		{
			ReportNoticeOnce($"No competency mapping found for session '{trimmed}'.");
		}

		return null;
	}

	private static void ReportNoticeOnce(string message)
	{
		bool shouldNotify = false;
		lock (_noticeLock)
		{
			var now = DateTime.UtcNow;
			if ((now - _lastNoticeUtc).TotalSeconds >= 10)
			{
				_lastNoticeUtc = now;
				shouldNotify = true;
			}
		}

		if (shouldNotify)
		{
			ErrorOverlayService.Instance.ShowNotice(message, title: "Curriculum Mapping Notice");
		}
	}
}