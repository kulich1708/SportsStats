using SportsStats.Application.Matches;
using SportsStats.Application.Players.DTOs.Responses;
using SportsStats.Application.Teams.DTOs.Responses;
using SportsStats.Domain.Matches.Goals;
using System;
using System.Collections.Generic;
using System.Text;

namespace ConsoleApp.Matches
{
	public class GoalsGenerator(
		MatchQueriesHandler matchQueriesHandler,
		MatchGoalService matchGoalService)
	{
		private readonly MatchQueriesHandler _matchQueriesHandle = matchQueriesHandler;
		private readonly MatchGoalService _matchGoalService = matchGoalService;
		private readonly Random _random = new();
		public async Task GenerateGoalsAsync(int matchId, int period)
		{
			var match = await _matchQueriesHandle.GetByIdAsync(matchId);

			List<int> teamIds = [match.HomeTeam.Id, match.AwayTeam.Id];
			List<List<int>> playerIds = [match.HomeTeamRoster.Select(p => p.Id).ToList(), match.AwayTeamRoster.Select(p => p.Id).ToList()];


			int goalsCount = _random.Next(1, 3);
			int endTime = match.Rules.MatchTimeRules.PeriodDurationSeconds;
			if (period >= match.Rules.MatchTimeRules.PeriodsCount)
			{
				if (match.Rules.MatchTimeRules.OvertimeRules!.GoalEndsOvertime &&
				match.Rules.MatchTimeRules.OvertimeRules.OvertimesCount == 1)
					goalsCount = 1;
				else if (match.Rules.MatchTimeRules.OvertimeRules!.GoalEndsOvertime)
					goalsCount = _random.Next(0, 1);
				endTime = match.Rules.MatchTimeRules.OvertimeRules.OvertimeDurationSeconds ?? 6000;
			}
			int lastTime = 0;
			for (int i = 0; i < goalsCount; i++)
				lastTime = await GenerateGoalAsync(lastTime, endTime, matchId, teamIds, playerIds);


		}
		async Task<int> GenerateGoalAsync(int startTime, int endTime, int matchId, List<int> teamIds, List<List<int>> playerIds)
		{
			int scoringTeamIndex = _random.Next(0, 2);
			int rosterCount = playerIds[scoringTeamIndex].Count;

			List<int> forbiddenPlayerIndexes = new();
			int goalScorerIndex = GeneratePlayerIndex(forbiddenPlayerIndexes, rosterCount);
			int goalScorerId = playerIds[scoringTeamIndex][goalScorerIndex];
			int? firstAssistIndex = null;
			int? secondAssistIndex = null;
			int? firstAssistId = null;
			int? secondAssistId = null;

			bool isFirstAssist = _random.Next(0, 5) != 0;
			if (isFirstAssist)
			{
				firstAssistIndex = GeneratePlayerIndex(forbiddenPlayerIndexes, rosterCount);
				firstAssistId = playerIds[scoringTeamIndex][firstAssistIndex.Value];

				bool isSecondAssist = _random.Next(0, 5) != 0;

				if (isSecondAssist)
				{
					secondAssistIndex = GeneratePlayerIndex(forbiddenPlayerIndexes, rosterCount);
					secondAssistId = playerIds[scoringTeamIndex][secondAssistIndex.Value];
				}
			}

			int time = _random.Next(startTime, endTime);
			int strengthInt = _random.Next(0, 20);
			GoalStrengthType strengthType = GoalStrengthType.EvenStrength;
			if (strengthInt == 0)
				strengthType = GoalStrengthType.Shorthanded;
			else if (strengthInt < 5)
				strengthType = GoalStrengthType.PowerPlay;


			int goalId = await _matchGoalService.AddGoalAsync(matchId, teamIds[scoringTeamIndex], goalScorerId, time);
			await _matchGoalService.FillGoalDetailsAsync(matchId, goalId, goalScorerId, firstAssistId, secondAssistId, strengthType);
			return time;
		}
		public int GeneratePlayerIndex(List<int> forbidden, int maxValue)
		{
			int index = _random.Next(0, maxValue);
			while (forbidden.Contains(index))
				index = _random.Next(0, maxValue);
			forbidden.Add(index);
			return index;
		}
	}
}
