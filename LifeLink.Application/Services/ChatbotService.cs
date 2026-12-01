
using System.Text.RegularExpressions;
using LifeLink.Application.DTOs.Chatbot;
using LifeLink.Application.Interfaces.Services;

namespace LifeLink.Application.Services;

public class ChatbotService : IChatbotService
{
    public ChatMessageResponse GetResponse(ChatMessageRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
        {
            throw new ArgumentException("Message cannot be empty.");
        }

        var message = Normalize(request.Message);

        if (ContainsAny(message,
            "hello", "hi", "hey",
            "good morning", "good afternoon", "good evening"))
        {
            return CreateResponse(
                "Greeting",
                """
                Hello! 👋 Welcome to LifeLink.

                I'm your LifeLink Assistant. I can guide you through donor registration, creating blood requests, finding requests, and tracking donations.

                What would you like help with?
                """,
                "How can I register as a donor?",
                "I need blood urgently",
                "How can I track my request?",
                "How do donors respond to requests?");
        }

        // Donor registration
        if (ContainsAny(message,
            "register as a donor",
            "register as donor",
            "become a donor",
            "join as a donor",
            "donor registration",
            "how can i register",
            "how do i register",
            "i want to register as a donor",
            "i want to donate blood"))
        {
            return CreateResponse(
                "RegisterDonor",
                """
                Thank you for your interest in becoming a blood donor! ❤️

                Follow these steps:

                1. Create an account or log in to LifeLink.
                2. Open the Donor Registration section.
                3. Enter your blood group.
                4. Select your city.
                5. Provide the required donor information.
                6. Submit your donor profile for verification.

                Once your profile is verified, you can manage your availability and respond to compatible blood requests.

                Please remember that actual donation eligibility must be assessed according to applicable medical guidance.
                """,
                "How can I check my verification status?",
                "How do I update my availability?",
                "How do donors respond to requests?");
        }

        // Create a blood request
        if (ContainsAny(message,
            "create a blood request",
            "create blood request",
            "need blood",
            "need blood urgently",
            "require blood",
            "request blood",
            "looking for blood",
            "find blood for patient"))
        {
            return CreateResponse(
                "CreateBloodRequest",
                """
                I can guide you through creating a blood request.

                Follow these steps:

                1. Log in to your LifeLink account.
                2. Open the Blood Requests section.
                3. Select Create Request.
                4. Select the required blood group.
                5. Enter the hospital name and address.
                6. Enter the number of units required.
                7. Select the urgency level.
                8. Submit your request.

                After submission, you can monitor donor responses and donation fulfillment from your dashboard.

                Important: If someone needs blood urgently, contact the treating hospital or emergency medical services immediately. Do not wait for a response from the application.
                """,
                "How can I track my request?",
                "How do donors respond to requests?",
                "How can I cancel my request?");
        }

        // Find available blood requests
        if (ContainsAny(message,
            "find blood requests",
            "find a blood request",
            "available blood requests",
            "show blood requests",
            "nearby blood requests",
            "requests near me",
            "donate blood near me"))
        {
            return CreateResponse(
                "FindBloodRequests",
                """
                As a donor, you can explore available blood requests in LifeLink.

                Follow these steps:

                1. Log in using your donor account.
                2. Open your Donor Dashboard.
                3. Find the available blood requests section.
                4. Review the blood group, hospital, location, and urgency.
                5. Open a request to view its details.
                6. Submit a response if you are eligible and willing to donate.

                LifeLink checks donor eligibility and blood group compatibility during the response workflow.
                """,
                "How do donors respond to requests?",
                "How do I update my availability?");
        }

        // Donor response workflow
        if (ContainsAny(message,
            "how do donors respond",
            "how can donors respond",
            "respond to a blood request",
            "respond to requests",
            "submit a response",
            "accept a blood request",
            "how to accept a request",
            "donor response"))
        {
            return CreateResponse(
                "DonorResponse",
                """
                Donors can respond to available blood requests through LifeLink.

                Follow these steps:

                1. Log in using your verified donor account.
                2. Open your Donor Dashboard.
                3. Browse available blood requests.
                4. Select a request to review its details.
                5. Check the blood group, hospital, location, and urgency.
                6. Submit your response if you are eligible and willing to donate.
                7. The requester can review and accept or reject your response.

                Important: An accepted response represents a commitment to donate. It does not mean that the donation is completed.
                """,
                "How can I find available requests?",
                "Can I withdraw a response?",
                "How is donation fulfillment tracked?");
        }

        // Track a blood request
        if (ContainsAny(message,
            "track my request",
            "track a request",
            "request status",
            "blood request status",
            "check my request",
            "fulfillment status",
            "check request progress"))
        {
            return CreateResponse(
                "TrackBloodRequest",
                """
                You can track your blood request from your dashboard.

                Follow these steps:

                1. Log in to your requester account.
                2. Open your Dashboard.
                3. Find your blood requests.
                4. Select the request you want to track.
                5. Review its current status and fulfillment progress.

                Common request statuses:

                - Open: The request is accepting donor responses.
                - Partially Fulfilled: Some required donation units have been confirmed.
                - Fulfilled: The required donation units have been confirmed.
                - Cancelled: The requester has cancelled the request.

                Remember: Accepted donor responses are commitments, not completed donations.
                """,
                "How do donors respond to requests?",
                "How can I cancel my request?",
                "What does partially fulfilled mean?");
        }

        // Donor verification
        if (ContainsAny(message,
            "verification",
            "verified",
            "pending approval",
            "donor approval",
            "profile pending",
            "verification status"))
        {
            return CreateResponse(
                "DonorVerification",
                """
                Donor verification helps maintain trust and reliability on LifeLink.

                To check your verification status:

                1. Log in to your donor account.
                2. Open your Donor Dashboard.
                3. Find your donor profile.
                4. Review the verification status.

                If your profile is pending, it is awaiting administrator review.

                If you need further assistance, contact the LifeLink administrator.
                """,
                "How do I update my donor profile?",
                "How do I update my availability?",
                "How do donors respond to requests?");
        }

        // Update availability
        if (ContainsAny(message,
            "update my availability",
            "change my availability",
            "donor availability",
            "available for donation",
            "not available for donation"))
        {
            return CreateResponse(
                "DonorAvailability",
                """
                You can manage your donor availability through your donor account.

                Follow these steps:

                1. Log in to LifeLink.
                2. Open your Donor Dashboard.
                3. Navigate to your donor profile or availability section.
                4. Review your current availability.
                5. Update it using the available controls.

                Only indicate that you are available when you are genuinely willing and eligible to donate.
                """,
                "How do I find available blood requests?",
                "How do donors respond to requests?");
        }

        // Cancel request
        if (ContainsAny(message,
            "cancel my request",
            "cancel a blood request",
            "cancel blood request",
            "withdraw my request"))
        {
            return CreateResponse(
                "CancelBloodRequest",
                """
                If you no longer need a blood request, you can use the cancellation option.

                Follow these steps:

                1. Log in to your requester account.
                2. Open your Dashboard.
                3. Find the blood request.
                4. Open its details.
                5. Use the cancellation option if it is available.
                6. Confirm the cancellation.

                Cancellation affects pending workflows. Already confirmed donations should be handled according to the application's donation workflow.
                """,
                "How can I track my request?",
                "What happens after a request is cancelled?");
        }

        // General help
        if (ContainsAny(message,
            "help",
            "what can you do",
            "what do you do",
            "features",
            "support",
            "what can you help me with"))
        {
            return CreateResponse(
                "GeneralHelp",
                """
                I'm here to help you use LifeLink! ❤️

                I can guide you through:

                1. Registering as a donor.
                2. Creating emergency blood requests.
                3. Finding available blood requests.
                4. Responding to blood requests as a donor.
                5. Tracking request status.
                6. Understanding donor verification.
                7. Managing donor availability.

                Select a suggested question or type your question.
                """,
                "How can I register as a donor?",
                "Create a blood request",
                "How do donors respond to requests?",
                "How can I track my request?");
        }

        return CreateResponse(
            "Unknown",
            """
            I'm sorry, I couldn't identify what you need help with.

            I can currently guide you through donor registration, blood requests, donor responses, request tracking, verification, and donor availability.

            Try one of the suggested questions below.
            """,
            "How can I register as a donor?",
            "I need blood urgently",
            "How do donors respond to requests?",
            "What can you help me with?");
    }

    private static string Normalize(string message)
    {
        var normalized = message.ToLowerInvariant();

        normalized = Regex.Replace(
            normalized,
            @"[^\w\s]",
            " ");

        return Regex.Replace(normalized, @"\s+", " ").Trim();
    }

    private static bool ContainsAny(
        string message,
        params string[] keywords)
    {
        return keywords.Any(keyword =>
        {
            var normalizedKeyword = Normalize(keyword);

            return $" {message} ".Contains(
                $" {normalizedKeyword} ",
                StringComparison.Ordinal);
        });
    }

    private static ChatMessageResponse CreateResponse(
        string intent,
        string message,
        params string[] suggestions)
    {
        return new ChatMessageResponse
        {
            Intent = intent,
            Message = message,
            SuggestedQuestions = suggestions.ToList()
        };
    }
}
